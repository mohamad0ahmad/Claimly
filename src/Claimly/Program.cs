using System.Threading;

partial class MainWindow
{
    [STAThread]
    public static int Main(string[] args)
    {
        bool testing = args.Contains("--test");
        string sandbox = null;
        try
        {
            if (args.Length == 2 && args[0] == "--audit")
            {
                Disk.Home = Path.GetFullPath(args[1]);
                var report = Catalog.Load(out var note);
                Console.WriteLine($"Profiles {report.Accounts.Count}, Epic {report.Accounts.Count(x => x.Store == "Epic")}, Steam {report.Accounts.Count(x => x.Store == "Steam")}, Local {report.Accounts.Count(x => x.Active.StartsWith(Disk.Home + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))}, warning characters {note.Length}");
                return 0;
            }

            using var mutex = new Mutex(true, testing ? "ClaimlyTest" : "ClaimlyLocalApp", out var only);
            if (!only)
            {
                if (testing)
                    throw new InvalidOperationException("Another smoke test is running.");
                MessageBox.Show("Claimly is already open.");
                return 0;
            }

            if (testing)
            {
                // Keep both ClaimlyLocal and its legacy sibling under the same temporary root.
                sandbox = Directory.CreateTempSubdirectory("Claimly-test-").FullName;
                Disk.Home = Path.Combine(sandbox, "ClaimlyLocal");
            }
            var app = new Application();
            SynchronizationContext.SetSynchronizationContext(new System.Windows.Threading.DispatcherSynchronizationContext(app.Dispatcher));
            if (!testing)
                return app.Run(new MainWindow());
            Test();
            return 0;
        }
        catch (Exception e)
        {
            if (testing || args.Contains("--audit"))
                Console.Error.WriteLine(e);
            else
                Err(e);
            return 1;
        }
        finally
        {
            if (sandbox != null)
            {
                try
                {
                    Directory.Delete(sandbox, recursive: true);
                }
                catch (IOException) { Console.Error.WriteLine("Temporary files are still in use."); }
                catch (UnauthorizedAccessException) { Console.Error.WriteLine("Could not clean up the test directory."); }
            }
        }
    }
}
