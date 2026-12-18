partial class MainWindow : Window
{
    Config cfg;
    StackPanel nav = Stack(), body = Stack();
    TextBlock status = T("", 13, Dim);
    string page = "Home", store = "Epic", filter = "All groups";
    Dictionary<string, string> urls = new() { { "Epic", "" }, { "Steam", "" } };
    bool test;
    public MainWindow(bool testing = false)
    {
        test = testing;
        Disk.Detect();
        cfg = Catalog.Load(out var warning);
        if (!test)
        {
            RestoreDeals();
            if (!File.Exists(Disk.FileName) && warning == "")
                try
                {
                    Disk.Save(cfg);
                }
                catch { warning = "Cannot save settings in ClaimlyLocal."; }
        }
        Title = "Claimly   •   Local";
        Width = 1220;
        Height = 845;
        MinWidth = 1020;
        MinHeight = 610;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        FontFamily = new FontFamily("Segoe UI");
        FontSize = 14;
        Background = Ink(Bg);
        var shell = new DockPanel { Background = Ink(Bg) };
        Content = shell;
        var sidebar = new DockPanel { Width = 175, Background = Ink("#131D30") };
        var logo = Stack();
        logo.Margin = new Thickness(12, 28, 15, 12);
        logo.Children.Add(T("  Claimly", 27, Mint, true));
        logo.Children.Add(T("    LOCAL", 11, Dim, true));
        logo.Children.Add(new Border { Height = 36 });
        logo.Children.Add(nav);
        var bottom = Stack();
        bottom.Margin = new Thickness(20, 12, 14, 22);
        bottom.Children.Add(T("PROFILE STORAGE", 11, Mint, true));
        bottom.Children.Add(T("On this computer", 13, Dim));
        DockPanel.SetDock(bottom, Dock.Bottom);
        sidebar.Children.Add(bottom);
        sidebar.Children.Add(logo);
        DockPanel.SetDock(sidebar, Dock.Left);
        shell.Children.Add(sidebar);
        var area = new DockPanel { Margin = new Thickness(28, 20, 28, 12) };
        shell.Children.Add(area);
        status.Margin = new Thickness(0, 10, 0, 5);
        DockPanel.SetDock(status, Dock.Bottom);
        area.Children.Add(status);
        area.Children.Add(new ScrollViewer { Content = body, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled });
        Draw();
        Say(warning != "" ? warning : "Claim opens the selected game in your saved browser. Confirm the price and account in the store.");
        if (!test)
        {
            Loaded += (_, _) => Refresh();
            var timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMinutes(5) };
            timer.Tick += (_, _) => ManualRefresh();
            timer.Start();
            var clock = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
            clock.Tick += (_, _) => { if (page == "Home") Draw(); };
            clock.Start();
        }
    }
    void Say(string s)
    {
        status.Text = s;
        status.ToolTip = s;
    }
    void Draw()
    {
        nav.Children.Clear();
        body.Children.Clear();
        foreach (var x in new[] { "Home", "Accounts", "Settings" })
        {
            var b = B(x, () => { page = x; Draw(); }, page == x ? Slate : "#131D30", page == x ? Mint : Dim);
            b.Height = 45;
            nav.Children.Add(b);
        }
        var h = Stack();
        h.Children.Add(T(page == "Home" ? "Free games" : page, 29, Text, true));
        h.Children.Add(T(page == "Accounts" ? cfg.Accounts.Count + " saved profiles   /   Drag the grip to reorder" : page == "Home" ? "Checked every 5 minutes while Claimly is running" : "Browsers, profile folders and recovery", 14, Dim));
        body.Children.Add(Line(h, page == "Accounts" ? B("+   Add account", () => Edit(null), Mint) : page == "Home" ? B(busy ? "Checking…" : "Refresh", ManualRefresh, Mint) : B("Detect browsers", () => { Disk.Detect(); Draw(); })));
        body.Children.Add(new Border { Height = 20 });
        if (page != "Settings")
            Unknown();
        if (page == "Accounts")
            Accounts();
        else if (page == "Settings")
            Settings();
        else
            Games();
    }
    void Open(Account a, string url)
    {
        Process.Start(Disk.Start(a, url));
        Say("Opened " + a.Name + " in " + a.Browser + ". Verify your account before claiming.");
    }
    async void All(string which, string url)
    {
        var list = cfg.Accounts.Where(x => x.Store == which).ToArray();
        if (list.Length == 0)
        {
            Say("Add a " + which + " account first.");
            return;
        }
        if (!Ask("Open " + (url == "" ? "the store" : "this game") + " for all " + list.Length + " " + which + " accounts across all groups?"))
            return;
        var errors = new List<string>();
        foreach (var a in list)
        {
            try
            {
                Open(a, url);
            }
            catch (Exception e) { errors.Add(a.Name + " — " + e.Message); }
            await Task.Delay(300);
        }
        Say("Opened " + (list.Length - errors.Count) + " of " + list.Length + " profiles.");
        if (errors.Count > 0)
            MessageBox.Show(string.Join("\n", errors), "Profiles not opened");
    }
    void Accounts()
    {
        var bar = Stack(true);
        foreach (var st in new[] { "Epic", "Steam" })
            bar.Children.Add(B(st + "   " + cfg.Accounts.Count(a => a.Store == st), () => { store = st; Draw(); }, store == st ? Mint : Slate));
        var groups = cfg.Accounts.Select(a => a.Group).Where(x => x != "").Distinct().OrderBy(x => x).Prepend("All groups").ToList();
        if (!groups.Contains(filter))
            filter = "All groups";
        var pick = Pick(groups, filter);
        pick.SelectionChanged += (_, _) => { filter = (string)pick.SelectedItem; Draw(); };
        body.Children.Add(Line(bar, pick));
        body.Children.Add(new Border { Height = 15 });
        var link = Input(urls[store]);
        link.TextChanged += (_, _) => urls[store] = link.Text;
        var controls = Stack();
        controls.Children.Add(T("Game URL   /   Leave blank to open the store", 13, Dim));
        controls.Children.Add(Line(link, B("Open All Accounts", () => All(store, link.Text), Mint)));
        body.Children.Add(Box(controls));
        int count = 0;
        foreach (var a in cfg.Accounts.Where(x => x.Store == store && (filter == "All groups" || filter == x.Group)))
        {
            count++;
            var grip = T("⠿", 24, Dim);
            grip.Cursor = Cursors.SizeAll;
            grip.Margin = new Thickness(0, 0, 12, 0);
            Point start = new();
            grip.MouseLeftButtonDown += (_, e) => start = e.GetPosition(this);
            grip.MouseMove += (_, e) => { if (e.LeftButton == MouseButtonState.Pressed && (e.GetPosition(this) - start).Length > 5) DragDrop.DoDragDrop(grip, new DataObject("ClaimlyId", a.Id), DragDropEffects.Move); };
            var info = Stack();
            info.VerticalAlignment = VerticalAlignment.Center;
            info.Children.Add(T(a.Name, 17, Text, true));
            info.Children.Add(T(string.Join("   •   ", new[] { a.Browser, a.Group, a.Email }.Where(v => v != "")), 13, Dim));
            var left = new DockPanel();
            left.Children.Add(grip);
            left.Children.Add(Face(a));
            left.Children.Add(info);
            var size = T("…", 12, Dim);
            size.Margin = new Thickness(6);
            MeasureProfile(a, size);
            var row = Box(Line(left, size, B("Edit", () => Edit(a)), B("Open", () => Open(a, link.Text), Mint), B("Remove", () => Remove(a), Slate, Red)));
            row.AllowDrop = true;
            row.DragOver += (_, e) => { e.Effects = e.Data.GetDataPresent("ClaimlyId") ? DragDropEffects.Move : DragDropEffects.None; e.Handled = true; };
            row.Drop += (_, e) =>
            {
                var from = cfg.Accounts.FirstOrDefault(x => x.Id == e.Data.GetData("ClaimlyId") as string);
                if (from == null || from == a || from.Store != a.Store)
                    return;
                int idx = cfg.Accounts.IndexOf(a);
                cfg.Accounts.Remove(from);
                cfg.Accounts.Insert(idx, from);
                Commit();
            };
            body.Children.Add(row);
        }
        if (count == 0)
        {
            var empty = Stack();
            empty.Children.Add(T("No " + store + " profiles here", 19, Text, true));
            empty.Children.Add(T("Add a profile or refresh Home to find existing folders. You only sign in through the browser.", 14, Dim));
            empty.Children.Add(Line(new Border(), B("New profile", () => Edit(null), Mint)));
            body.Children.Add(Box(empty, Paper, 26));
        }
    }
    async void MeasureProfile(Account a, TextBlock size)
    {
        var paths = a.Paths.Values.Distinct().ToList();
        size.ToolTip = string.Join("\n", paths);
        try
        {
            var n = await Task.Run(() => paths.Sum(Disk.Size));
            size.Text = Directory.Exists(a.Active) ? (n > 1073741824 ? (n / 1073741824d).ToString("0.0") + " GB" : (n / 1048576d).ToString("0.0") + " MB") : "Missing";
        }
        catch { size.Text = "—"; }
    }
    void Commit()
    {
        try
        {
            Disk.Save(cfg);
            Draw();
        }
        catch (Exception e) { Err(e); }
    }
}
