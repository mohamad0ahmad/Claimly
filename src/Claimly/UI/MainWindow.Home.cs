partial class MainWindow
{
    bool busy;
    Dictionary<string, List<Deal>> offers = new();
    Dictionary<string, string> message = new();
    Dictionary<string, ImageSource> pictures = new();
    async void Art(Image image, string link)
    {
        if (test || !Uri.TryCreate(link, UriKind.Absolute, out var uri) || uri.Scheme != "https" || !new[] { "cdn1.epicgames.com", "cdn2.epicgames.com", "cdn.unrealengine.com", "www.gamerpower.com", "gamerpower.com", "www.gamerpower.net", "gamerpower.net", "shared.akamai.steamstatic.com" }.Contains(uri.Host))
            return;
        try
        {
            if (!pictures.TryGetValue(link, out var pic))
            {
                var bytes = await Deals.Web.GetByteArrayAsync(uri);
                pic = await Task.Run(() => Bitmap(bytes, 480));
                pictures[link] = pic;
            }
            image.Source = pic;
        }
        catch { }
    }

    readonly string[] shops = { "Epic", "Steam" };
    Dictionary<string, string> chosen = new();
    Dictionary<string, string> errors = new();
    Dictionary<string, string> missingSources = new();
    static string Cache(string s) => Path.Combine(Disk.Home, s + "-deals.json");
    static bool Live(Deal d) => d.Until == null || d.Until > DateTimeOffset.Now;
    static string TimeLeft(Deal d)
    {
        if (!d.Until.HasValue)
            return d.End == "Not announced" || d.End == "Check store" ? "End time unavailable" : "Ends " + d.End;
        var span = d.Until.Value - DateTimeOffset.Now;
        var left = span.TotalDays >= 1 ? $"{span.Days}d {span.Hours}h" : span.TotalHours >= 1 ? $"{span.Hours}h {span.Minutes}m" : $"{Math.Max(1, Math.Ceiling(span.TotalMinutes))}m";
        return (d.Source == "GamerPower" ? "~" : "") + left + " left   ·   " + d.Until.Value.ToLocalTime().ToString("dd MMM, HH:mm");
    }
    void RestoreDeals()
    {
        foreach (var s in shops)
            try
            {
                if (File.Exists(Cache(s)) && File.GetLastWriteTimeUtc(Cache(s)) > DateTime.UtcNow.AddHours(-24))
                {
                    offers[s] = JsonSerializer.Deserialize<List<Deal>>(File.ReadAllText(Cache(s))).
                    Where(d => d.Store == s && Live(d) && (d.Link == "" || Disk.Url(s, d.Link) == d.Link)).ToList();
                    message[s] = "Saved " + File.GetLastWriteTime(Cache(s)).ToString("dd MMM HH:mm");
                }
            }
            catch { }
    }
    void ManualRefresh()
    {
        string warning = "";
        Catalog.Scan(cfg, ref warning);
        if (warning != "")
            Say(warning);
        Draw();
        Refresh();
    }
    async void Refresh()
    {
        if (busy)
            return;
        busy = true;
        if (page == "Home")
            Draw();
        await Task.WhenAll(shops.Select(async shop =>
        {
            try
            {
                var result = await Deals.Load(shop);
                errors.Remove(shop);
                if (result.MissingSource != null)
                {
                    missingSources[shop] = result.MissingSource;
                    // Keep the last complete cache when a provider drops out.
                    if (result.Items.Count > 0)
                    {
                        offers[shop] = result.Items;
                        message[shop] = "Partial results";
                    }
                    else if (offers.TryGetValue(shop, out var previous) && previous.Any(Live))
                        message[shop] = "Previous results";
                    return;
                }
                missingSources.Remove(shop);
                offers[shop] = result.Items;
                message[shop] = "Updated " + DateTime.Now.ToString("HH:mm");
                try
                {
                    Directory.CreateDirectory(Disk.Home);
                    File.WriteAllText(Cache(shop), JsonSerializer.Serialize(result.Items));
                }
                catch { }
            }
            catch (Exception e) { errors[shop] = e.GetBaseException().Message; }
            if (page == "Home")
                Draw();
        }));
        busy = false;
        if (page == "Home")
            Draw();
    }
    void Unknown()
    {
        foreach (var a in cfg.Accounts.Where(x => x.Store == "Unassigned"))
        {
            var info = Stack();
            info.Children.Add(T(a.Name + "   /   Choose a store", 15, "#FFD490", true));
            info.Children.Add(T(a.Browser + "   ·   " + Path.GetFileName(a.Active), 12, Dim));
            body.Children.Add(Box(Line(info, B("Assign & rename", () => Edit(a)), B("Remove", () => Remove(a), Slate, Red)), Paper, 10));
        }
    }
    void Games()
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new());
        grid.ColumnDefinitions.Add(new());
        body.Children.Add(grid);
        for (int i = 0; i < 2; i++)
        {
            var shop = shops[i];
            var accent = i == 0 ? Mint : "#8AC3FF";
            var column = Stack();
            column.Margin = new Thickness(i * 8, 0, (1 - i) * 8, 0);
            Grid.SetColumn(column, i);
            grid.Children.Add(column);
            var games = offers.GetValueOrDefault(shop, new()).Where(Live).ToList();
            var list = cfg.Accounts.Where(x => x.Store == shop).ToList();
            var header = Stack();
            header.Children.Add(T(shop == "Epic" ? "Epic Games" : "Steam", 21, Text, true));
            bool failed = errors.ContainsKey(shop);
            bool incomplete = missingSources.TryGetValue(shop, out var missing) && !failed;
            var status = message.GetValueOrDefault(shop, "Retry with Refresh");
            if (failed)
                status = "Offline  ·  " + status;
            else if (incomplete)
                status = missing + " unavailable  ·  " + status;
            var msg = T(busy ? "Checking…" : status, 12, failed || incomplete ? "#FFCA82" : Dim);
            if (failed)
                msg.ToolTip = errors[shop];
            header.Children.Add(msg);
            column.Children.Add(Line(header, B(shop == "Epic" ? "Epic Store" : "GamerPower", () => Process.Start(new ProcessStartInfo(shop == "Epic" ? "https://store.epicgames.com/en-US/free-games" : "https://www.gamerpower.com/") { UseShellExecute = true }), Paper, accent)));
            column.Children.Add(new Border { Height = 10 });
            var active = games.FirstOrDefault(x => x.Link == chosen.GetValueOrDefault(shop) && x.Link != "") ?? games.FirstOrDefault(x => x.Link != "");
            if (active != null)
                chosen[shop] = active.Link;
            if (games.Count == 0)
            {
                var blank = Stack();
                blank.Children.Add(T(busy ? "Looking for offers…" : failed ? "Could not check offers" : incomplete ? "Could not check all sources" : "No free-to-keep games found", 16, Text, true));
                var note = T(failed ? "Hover over Offline for details. You can still open the store." : incomplete ? "Try Refresh to check both sources again." : "Games will appear here when an offer starts.", 13, Dim);
                note.TextWrapping = TextWrapping.Wrap;
                blank.Children.Add(note);
                column.Children.Add(Box(blank));
            }
            foreach (var game in games)
            {
                bool selected = game == active;
                var art = new Grid { Width = 94, Height = 62, Background = Ink(Slate), Margin = new Thickness(0, 0, 12, 0) };
                var mark = T(shop.ToUpper(), 12, accent, true);
                mark.HorizontalAlignment = HorizontalAlignment.Center;
                art.Children.Add(mark);
                var image = new Image { Stretch = Stretch.UniformToFill };
                art.Children.Add(image);
                Art(image, game.Art);
                var desc = Stack();
                desc.Children.Add(T(selected ? "SELECTED   /   FREE" : "FREE TO KEEP", 10, accent, true));
                desc.Children.Add(T(game.Title, 15, Text, true));
                desc.Children.Add(T(TimeLeft(game), 12, Dim));
                var row = new DockPanel();
                row.Children.Add(art);
                row.Children.Add(desc);
                var card = Box(row, selected ? "#213450" : Paper, 11);
                card.BorderBrush = Ink(selected ? accent : Slate);
                card.BorderThickness = new Thickness(1);
                card.ToolTip = game.Title + "\n" + game.Source + " • " + game.End + (game.Link == "" ? "\nFind on Steam" : "\nSelect for all accounts below");
                card.Cursor = Cursors.Hand;
                card.MouseLeftButtonUp += (_, _) =>
                {
                    if (game.Link == "")
                    {
                        Process.Start(new ProcessStartInfo("https://store.steampowered.com/search/?term=" + Uri.EscapeDataString(game.Title)) { UseShellExecute = true });
                        return;
                    }
                    chosen[shop] = game.Link;
                    Draw();
                };
                if (game.Link.Contains("/search/"))
                    desc.Children.Add(T("Opens store search", 12, "#FFCA82"));
                if (game.Link == "")
                    desc.Children.Add(T("Find on Steam • link unavailable", 12, "#FFCA82"));
                column.Children.Add(card);
            }
            void Launch(Account a = null)
            {
                if (active != null && !Live(active))
                {
                    Draw();
                    Say("That offer has ended.");
                    return;
                }
                var url = active?.Link ?? "";
                if (a == null)
                    All(shop, url);
                else
                    Open(a, url);
            }
            var title = Stack();
            title.Children.Add(T("Accounts   /   " + list.Count, 16, Text, true));
            title.Children.Add(T(active?.Title ?? "Open store", 12, accent, true));
            var actions = Line(title, B("+ Add", () => { store = shop; Edit(null); }));
            actions.Margin = new Thickness(0, 6, 0, 8);
            column.Children.Add(actions);
            foreach (var a in list)
            {
                var info = Stack();
                info.VerticalAlignment = VerticalAlignment.Center;
                info.Children.Add(T(a.Name, 15, Text, true));
                info.Children.Add(T(a.Browser + (a.Group == "" ? "" : "  •  " + a.Group), 12, Dim));
                var left = new DockPanel();
                left.Children.Add(Face(a));
                left.Children.Add(info);
                column.Children.Add(Box(Line(left, B("Edit", () => Edit(a)), B(active == null ? "Store" : active.Link.Contains("/search/") ? "Search" : "Claim", () => Launch(a), accent, Bg)), Paper, 10));
            }
            if (list.Count > 0)
                column.Children.Add(B("Open All Accounts", () => Launch(), Slate, accent));
        }
    }
}
