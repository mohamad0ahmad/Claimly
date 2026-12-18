using Microsoft.VisualBasic.FileIO;

static class Disk
{
    public static string Home = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ClaimlyLocal");
    public static string FileName => Path.Combine(Home, "settings.json");
    public static Dictionary<string, string> Installed = new();
    static readonly string[] types = { "Brave", "Edge", "Chrome", "Firefox" };
    static JsonSerializerOptions options = new() { WriteIndented = true, IgnoreReadOnlyProperties = true };
    public static void Detect()
    {
        Installed.Clear();
        string[] paths = { @"BraveSoftware\Brave-Browser\Application\brave.exe", @"Microsoft\Edge\Application\msedge.exe", @"Google\Chrome\Application\chrome.exe", @"Mozilla Firefox\firefox.exe" };
        foreach (var (rel, i) in paths.Select((x, i) => (x, i)))
        {
            string key = @"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\" + Path.GetFileName(rel);
            var pathsToTry = new[] { "ProgramW6432", "ProgramFiles", "ProgramFiles(x86)", "LocalAppData" }.Select(x => Path.Combine(Environment.GetEnvironmentVariable(x) ?? "", rel)).ToList();
            foreach (var hive in new[] { Registry.LocalMachine, Registry.CurrentUser })
                try
                {
                    using var k = hive.OpenSubKey(key);
                    pathsToTry.Add((k?.GetValue("") as string)?.Trim('"'));
                }
                catch { }
            var found = pathsToTry.FirstOrDefault(x => File.Exists(x) && Path.IsPathFullyQualified(x) && Path.GetFileName(x).Equals(Path.GetFileName(rel), StringComparison.OrdinalIgnoreCase));
            if (found != null)
                Installed[types[i]] = found;
        }
    }
    public static void Save(Config c, string path = null)
    {
        path ??= FileName;
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var tmp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(c, options));
        File.Move(tmp, path, true);
    }
    public static Config Read(string path)
    {
        if (new FileInfo(path).Length > 64000000)
            throw new Exception("File too large.");
        var raw = File.ReadAllText(path);
        using var doc = JsonDocument.Parse(raw);
        if (doc.RootElement.GetProperty("Version").GetInt32() != 2 || !doc.RootElement.TryGetProperty("Accounts", out _))
            throw new Exception("Choose a Claimly backup.");
        var c = JsonSerializer.Deserialize<Config>(raw);
        if (c.Hidden == null || !types.Contains(c.Default) || !Local(c.Root) || c.Accounts.Select(a => a.Id).Distinct().Count() != c.Accounts.Count)
            throw new Exception("Invalid settings.");
        foreach (var a in c.Accounts)
        {
            if (!Guid.TryParseExact(a.Id, "N", out _) || string.IsNullOrWhiteSpace(a.Name) || a.Email == null || a.Group == null || a.Photo == null || !Regex.IsMatch(a.Color, "^#[0-9a-fA-F]{6}$") || !types.Contains(a.Browser) || a.Store is not ("Steam" or "Epic" or "Unassigned") || a.Paths.Any(p => !types.Contains(p.Key) || !Local(p.Value)))
                throw new Exception("Invalid profile record.");
        }
        return c;
    }
    public static bool Local(string p) => !string.IsNullOrEmpty(p) && Regex.IsMatch(p, @"^[a-zA-Z]:\\") && Path.GetFullPath(p).Equals(p, StringComparison.OrdinalIgnoreCase) && !p.Contains('"');
    public static string NewPath(string root, string browser, string id) => Path.Combine(root, browser, id);
    public static void Provision(Account a, string root)
    {
        if (a.Active != "")
            return;
        string path = NewPath(root, a.Browser, a.Id);
        if (Directory.Exists(path))
            throw new Exception("Folder exists. Refresh Home to detect existing profiles.");
        Directory.CreateDirectory(path);
        File.WriteAllText(Path.Combine(path, ".claimly-v2"), a.Browser + "|" + a.Id);
        a.Paths[a.Browser] = path;
    }
    public static bool Owned(Account a, string b, string p)
    {
        var marker = Path.Combine(p, ".claimly-v2");
        if (!Local(p) || Path.GetFileName(p) != a.Id || Path.GetFileName(Path.GetDirectoryName(p)) != b || !File.Exists(marker) || File.ReadAllText(marker) != b + "|" + a.Id)
            return false;
        for (var d = new DirectoryInfo(p); d != null; d = d.Parent)
        if (d.Attributes.HasFlag(FileAttributes.ReparsePoint))
            return false;
        return true;
    }
    public static void CheckLink(string path, string b)
    {
        if (!Local(path) || !Directory.Exists(path))
            throw new Exception("Choose a local profile folder.");
        var marker = Path.Combine(path, ".claimly-v2");
        if (File.Exists(marker))
        {
            if (!File.ReadAllText(marker).StartsWith(b + "|"))
                throw new Exception("This profile belongs to another browser.");
        }
        else if (b == "Firefox" ? !File.Exists(Path.Combine(path, "prefs.js")) : !File.Exists(Path.Combine(path, "Local State")))
            throw new Exception("Select the original profile root (Local State for Chromium, prefs.js for Firefox).");
    }
    public static long Size(string path)
    {
        if (!Directory.Exists(path))
            return 0;
        long sum = 0;
        var opts = new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint, IgnoreInaccessible = true };
        try
        {
            foreach (var f in new DirectoryInfo(path).EnumerateFiles("*", opts))
                try
                {
                    sum += f.Length;
                }
                catch (IOException) { }
        }
        catch (IOException) { }
        return sum;
    }
    public static void RemoveData(Account a, Config c)
    {
        var list = a.Paths.Where(k => Directory.Exists(k.Value)).ToList();
        foreach (var p in list)
        {
            if (!Owned(a, p.Key, p.Value) || c.Accounts.Where(x => x != a).SelectMany(x => x.Paths.Values).Any(q => q.Equals(p.Value, StringComparison.OrdinalIgnoreCase) || q.StartsWith(p.Value + "\\", StringComparison.OrdinalIgnoreCase)))
                throw new Exception("Linked or shared folders are protected. Use Remove only.");
        }
        foreach (var p in list)
            FileSystem.DeleteDirectory(p.Value, UIOption.AllDialogs, RecycleOption.SendToRecycleBin, UICancelOption.ThrowException);
    }
    public static string Url(string store, string raw)
    {
        string host = store == "Epic" ? "store.epicgames.com" : "store.steampowered.com";
        if (string.IsNullOrWhiteSpace(raw))
            return "https://" + host + (store == "Epic" ? "/en-US/free-games" : "/");
        if (store == "Steam" && Regex.IsMatch(raw, @"^https://store\.steampowered\.com/search/\?term=[A-Za-z0-9%_.~-]+$"))
            return raw;
        if (!Uri.TryCreate(raw.Trim(), UriKind.Absolute, out var u) || u.Host != host || u.Scheme != "https" || u.UserInfo != "" || !u.IsDefaultPort || !Regex.IsMatch(u.AbsolutePath, store == "Epic" ? @"^/(?:[a-zA-Z-]+/)?p/[\w-]+/?$" : @"^/app/\d+(?:/[^/]*)?/?$"))
            throw new Exception("Paste a direct " + store + " product URL.");
        return "https://" + host + u.AbsolutePath;
    }
    public static ProcessStartInfo Start(Account a, string raw)
    {
        if (!Installed.TryGetValue(a.Browser, out string exe))
            throw new Exception(a.Browser + " is missing. Edit the account.");
        if (!Directory.Exists(a.Active))
            throw new Exception("Missing folder for " + a.Name + ". Restore the folder or choose Fresh profile in Edit.");
        CheckLink(a.Active, a.Browser);
        var psi = new ProcessStartInfo(exe) { UseShellExecute = false };
        if (a.Browser == "Firefox")
        {
            psi.ArgumentList.Add("-no-remote");
            psi.ArgumentList.Add("-profile");
            psi.ArgumentList.Add(a.Active);
        }
        else
        {
            psi.ArgumentList.Add("--no-first-run");
            psi.ArgumentList.Add("--no-default-browser-check");
            psi.ArgumentList.Add("--user-data-dir=" + a.Active);
        }
        psi.ArgumentList.Add(Url(a.Store, raw));
        return psi;
    }
}
