partial class MainWindow
{
    Window Dialog(string title, StackPanel p, int h)
    {
        return new Window { Owner = this, Title = title, WindowStartupLocation = WindowStartupLocation.CenterOwner, Width = 570, Height = Math.Min(h, SystemParameters.WorkArea.Height - 30), Background = Ink(Bg), FontSize = 14, Content = new ScrollViewer { Content = p, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(22) } };
    }
    void Edit(Account old)
    {
        var a = old == null ? new Account { Browser = cfg.Default, Store = store, Group = filter == "All groups" ? "" : filter } : JsonSerializer.Deserialize<Account>(JsonSerializer.Serialize(old));
        var p = Stack();
        var win = Dialog(old == null ? "Add account" : "Edit account", p, 755);
        void Field(string title, UIElement c)
        {
            var l = T(title, 13, Dim, true);
            l.Margin = new Thickness(0, 10, 0, 4);
            p.Children.Add(l);
            p.Children.Add(c);
        }
        var name = Input(a.Name);
        name.MaxLength = 75;
        var mail = Input(a.Email);
        var group = Input(a.Group);
        var shop = Pick(new[] { "Epic", "Steam" }, a.Store);
        shop.IsEnabled = true;
        if (a.Store == "Unassigned")
            shop.SelectedIndex = -1;
        var browser = Pick(Disk.Installed.Keys.Append(a.Browser).Concat(a.Paths.Keys).Distinct(), a.Browser);
        var header = Stack(true);
        var preview = Stack();
        header.Children.Add(preview);
        void Update()
        {
            preview.Children.Clear();
            preview.Children.Add(Face(a));
        }
        name.TextChanged += (_, _) => { a.Name = name.Text.Trim(); Update(); };
        Update();
        header.Children.Add(B("Photo", () =>
        {
            var d = new OpenFileDialog { Filter = "Image|*.jpg;*.jpeg;*.png;*.bmp" };
            if (d.ShowDialog() == true)
            {
                a.Photo = Avatar(d.FileName);
                Update();
            }
        }));
        header.Children.Add(B("Clear", () => { a.Photo = ""; Update(); }));
        foreach (var c in new[] { Mint, "#A899FF", "#FFBA72", "#F589AA", "#78B5FF", "#DBED89" })
        {
            var dot = B(" ", () => { a.Color = c; Update(); }, c);
            dot.Width = 31;
            dot.Height = 32;
            dot.Padding = new Thickness(0);
            header.Children.Add(dot);
        }
        p.Children.Add(header);
        Field("Account name", name);
        Field("Email   ·   optional", mail);
        Field("Group   ·   use the same name to group accounts", group);
        Field("Store", shop);
        Field("Browser   ·   switching keeps the previous folder", browser);
        var label = T("", 12, Mint);
        label.TextWrapping = TextWrapping.Wrap;
        void PathLabel()
        {
            var next = (string)browser.SelectedItem;
            if (old?.Store == "Unassigned" && a.Active != "" && !a.Paths.ContainsKey(next) && !File.Exists(Path.Combine(a.Active, ".claimly-v2")) && a.Browser != "Firefox" && next != "Firefox")
            {
                a.Paths[next] = a.Active;
                a.Paths.Remove(a.Browser);
            }
            a.Browser = next;
            label.Text = a.Active == "" ? "New folder in " + cfg.Root : a.Active;
        }
        browser.SelectionChanged += (_, _) => PathLabel();
        PathLabel();
        Field("Profile folder", label);
        var buttons = Stack(true);
        buttons.Children.Add(B("Fresh profile", () =>
        {
            if (a.Active != "" && Ask("Keep the old data on disk but unlink this browser path?"))
            {
                a.Paths.Remove(a.Browser);
                PathLabel();
            }
        }));
        p.Children.Add(buttons);
        p.Children.Add(T("When changing browsers, sign in once in the new profile.", 13, Dim));
        var save = B(old == null ? "Save & open" : "Save changes", () =>
        {
            a.Name = name.Text.Trim();
            a.Email = mail.Text.Trim();
            a.Group = group.Text.Trim();
            a.Store = (string)shop.SelectedItem;
            if (a.Store == null)
                throw new Exception("Choose Epic or Steam.");
            if (a.Name == "" || a.Group == "All groups" || cfg.Accounts.Any(x => x != old && x.Store == a.Store && x.Name.Equals(a.Name, StringComparison.OrdinalIgnoreCase)))
                throw new Exception("Choose a unique name and a valid group.");
            if (a.Email != "" && !System.Net.Mail.MailAddress.TryCreate(a.Email, out _))
                throw new Exception("Check the email address.");
            if (a.Active == "" && !Disk.Installed.ContainsKey(a.Browser))
                throw new Exception("Choose an installed browser.");
            var root = cfg.Root;
            if (a.Active == "" && Directory.Exists(Disk.NewPath(root, a.Browser, a.Id)))
                root = Path.Combine(root, "Fresh-" + Guid.NewGuid().ToString("N"));
            Disk.Provision(a, root);
            if (old == null)
                cfg.Accounts.Add(a);
            else
                cfg.Accounts[cfg.Accounts.IndexOf(old)] = a;
            if (old != null)
                cfg.Hidden.AddRange(old.Paths.Values.Except(a.Paths.Values));
            store = a.Store;
            filter = "All groups";
            Commit();
            win.Close();
            if (old == null)
                Open(a, "");
        }, Mint);
        p.Children.Add(Line(new Border { Height = 56 }, B("Cancel", win.Close), save));
        if (test)
        {
            win.Show();
            win.UpdateLayout();
            win.Close();
        }
        else
            win.ShowDialog();
    }
    void Remove(Account a)
    {
        var p = Stack();
        var win = Dialog("Remove profile", p, 390);
        p.Children.Add(T("Remove " + a.Name + "?", 22, Text, true));
        p.Children.Add(T("Close its browser windows before deleting profile data.", 14, Dim));
        foreach (var pair in a.Paths)
            p.Children.Add(T(pair.Key + "   " + pair.Value, 12, Dim));
        void Finish()
        {
            cfg.Hidden.AddRange(a.Paths.Values);
            cfg.Accounts.Remove(a);
            Commit();
            win.Close();
        }
        p.Children.Add(B("Remove only • keep all folders", Finish, Mint));
        var delete = B("Remove and delete managed profile folders", () =>
        {
            if (!Ask("Delete all listed browser data for " + a.Name + " including sessions and history? This may be permanent."))
                return;
            Disk.RemoveData(a, cfg);
            Finish();
        }, Slate, Red);
        delete.IsEnabled = a.Paths.Count > 0 && a.Paths.All(x => Disk.Owned(a, x.Key, x.Value));
        p.Children.Add(delete);
        if (!delete.IsEnabled)
            p.Children.Add(T("Linked, missing or external folders are protected.", 13, Dim));
        p.Children.Add(B("Cancel", win.Close));
        if (test)
        {
            win.Show();
            win.Close();
        }
        else
            win.ShowDialog();
    }
    void Settings()
    {
        var s = Stack();
        s.Children.Add(T("Default browser", 18, Text, true));
        foreach (var pair in Disk.Installed)
            s.Children.Add(T(pair.Key + "    •    " + pair.Value, 12, Dim));
        if (Disk.Installed.Count > 0)
        {
            var pick = Pick(Disk.Installed.Keys, Disk.Installed.ContainsKey(cfg.Default) ? cfg.Default : Disk.Installed.Keys.First());
            s.Children.Add(Line(pick, B("Set default", () => { cfg.Default = (string)pick.SelectedItem; Commit(); Say("Default for new accounts: " + cfg.Default); }, Mint)));
        }
        else
            s.Children.Add(T("No supported browser detected.", 14, Red));
        s.Children.Add(T("New profiles use " + cfg.Default + ". Existing profiles keep their browser.", 13, Dim));
        body.Children.Add(Box(s));
        var st = Stack();
        st.Children.Add(T("Storage", 18, Text, true));
        st.Children.Add(T(cfg.Root, 14, Mint));
        st.Children.Add(T("New profiles only. Existing folders stay in place. Refresh Home to detect copied profiles.", 13, Dim));
        var row = Stack(true);
        row.Children.Add(B("Choose location", () =>
        {
            var f = Folder();
            if (f == null)
                return;
            if (!Disk.Local(f))
                throw new Exception("Select a local drive.");
            var dest = Path.Combine(f, "ClaimlyProfiles");
            Directory.CreateDirectory(dest);
            cfg.Root = dest;
            Commit();
        }));
        row.Children.Add(B("Open folder", () => { Directory.CreateDirectory(cfg.Root); Process.Start(new ProcessStartInfo(cfg.Root) { UseShellExecute = true }); }));
        st.Children.Add(row);
        body.Children.Add(Box(st));
        var back = Stack();
        back.Children.Add(T("Backup & restore", 18, Text, true));
        back.Children.Add(T("Includes names, emails, groups, photos, browser settings and paths.", 14, Dim));
        back.Children.Add(T("No passwords or sessions. Keep this JSON file private.", 14, Dim));
        var line = Stack(true);
        line.Children.Add(B("Export backup", () => { var d = new SaveFileDialog { FileName = "Claimly-" + DateTime.Now.ToString("yyyy-MM-dd-HHmmss") + ".json", Filter = "Claimly backup|*.json" }; if (d.ShowDialog() == true) { Disk.Save(cfg, d.FileName); Say("Backup exported."); } }, Mint));
        line.Children.Add(B("Import backup", () =>
        {
            var d = new OpenFileDialog { Filter = "Claimly backup|*.json" };
            if (d.ShowDialog() != true)
                return;
            var imported = Disk.Read(d.FileName);
            if (!Ask("Restore " + imported.Accounts.Count + " profiles from this trusted backup? This replaces settings and the list. Your browser folders stay untouched."))
                return;
            string path = Path.Combine(Disk.Home, "Before-restore-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".json");
            Disk.Save(cfg, path);
            cfg = imported;
            Commit();
            Say("Restored. Previous list saved at " + path);
        }));
        back.Children.Add(line);
        body.Children.Add(Box(back));
    }
}
