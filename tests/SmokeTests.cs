partial class MainWindow
{
    static void Test()
    {

        void Check(bool ok, string text)
        {
            if (!ok)
                throw new Exception(text);
            Console.WriteLine("PASS " + text);
        }
        // Exercise every launch command without depending on a browser installation.
        foreach (var browser in new[] { "Brave", "Edge", "Chrome", "Firefox" })
            Disk.Installed[browser] = Path.Combine(Disk.Home, browser + ".exe");
        var c = new Config { Default = "Brave" };
        var a = new Account { Name = "Nova", Group = "Family", Email = "demo@example.org", Browser = c.Default };
        var b = new Account { Name = "Orbit", Browser = c.Default };
        c.Accounts.AddRange([a, b]);
        Disk.Provision(a, c.Root);
        Disk.Provision(b, c.Root);
        var first = a.Active;
        Check(a.Active != b.Active && Disk.Owned(a, a.Browser, a.Active) && !Disk.Owned(b, b.Browser, a.Active), "Separate folders / external deletion guard");
        foreach (var browser in Disk.Installed.Keys)
        {
            a.Browser = browser;
            Disk.Provision(a, c.Root);
            var start = Disk.Start(a, "https://store.epicgames.com/en-US/p/test");
            Check(!start.UseShellExecute && start.ArgumentList.Contains(browser == "Firefox" ? a.Active : "--user-data-dir=" + a.Active) && start.ArgumentList.Last() == "https://store.epicgames.com/en-US/p/test", browser + " launch arguments");
        }
        a.Browser = c.Default;
        Check(a.Active == first, "Switch back to saved session directory");
        var p = Path.Combine(Disk.Home, "export.json");
        Disk.Save(c, p);
        var restored = Disk.Read(p);
        Check(restored.Accounts[0].Active == first && restored.Accounts[0].Email == a.Email && restored.Accounts[0].Group == a.Group && Disk.Size(first) > 0, "Backup round-trip and size");
        Disk.Save(restored);
        Check(Disk.Url("Steam", "https://store.steampowered.com/app/123/Game/?ref=test") == "https://store.steampowered.com/app/123/Game/", "Steam product URL");
        bool bad = false;
        try
        {
            Disk.Url("Epic", "https://store.epicgames.com.other.org/p/test");
        }
        catch { bad = true; }
        Check(bad, "Blocked incorrect domain");
        const string sample = """
 {"data":{"Catalog":{"searchStore":{"elements":[{"title":"Fixture","price":{"totalPrice":{"discountPrice":0,"originalPrice":500}},"offerMappings":[{"pageSlug":"fixture"}],"keyImages":[{"type":"OfferImageWide","url":"sample"}],"promotions":{"promotionalOffers":[{"promotionalOffers":[{"startDate":"2020-01-01T00:00:00Z","endDate":"2099-12-01T00:00:00Z"}]}]}}]}}}}
 """;
        var epic = Deals.Epic(sample).Single();
        Check(Deals.Epic(sample.Replace("500", "0")).Single().Link == epic.Link, "Epic temporary promotion with zero original price");
        Check(!Deals.Epic(sample.Replace("2099", "2021")).Any(), "Expired Epic offer excluded");
        Check(!Deals.Epic(sample.Replace("2020", "2098")).Any(), "Upcoming Epic offer excluded");
        var steam = Deals.Steam("""
 [{"title":"Orbit (Steam) Giveaway","type":"Game","platforms":"Steam","status":"Active","image":"sample","end_date":"2099-12-01 12:30:00"},{"title":"Weekend","type":"Game","platforms":"Steam","status":"Active"}]
 """).Single();
        Check(epic.Link.EndsWith("/fixture") && epic.Art == "sample" && epic.Until?.UtcDateTime.Year == 2099 && steam.Title == "Orbit" && steam.Until?.Year == 2099, "Offer fixtures, image fields, dates, exclusions");
        var unavailable = Task.FromException<List<Deal>>(new IOException("Offline"));
        var empty = Task.FromResult(new List<Deal>());
        var partialResult = Deals.CombineSteam(unavailable, Task.FromResult(new List<Deal> { steam })).GetAwaiter().GetResult();
        Check(partialResult.MissingSource == "Steam Store" && partialResult.Items.Single().Link.EndsWith("?term=Orbit"), "Partial Steam results and search fallback");
        Check(Deals.CombineSteam(empty, unavailable).GetAwaiter().GetResult().MissingSource == "GamerPower", "Partial Steam response with no offers");
        Check(Deals.CombineSteam(empty, empty).GetAwaiter().GetResult().MissingSource == null, "Both Steam sources returned no offers");
        bool offline = false;
        try { Deals.CombineSteam(unavailable, unavailable).GetAwaiter().GetResult(); }
        catch (System.Net.Http.HttpRequestException) { offline = true; }
        Check(offline, "Both Steam sources unavailable");
        Check(!Deals.Rows("""<a class="search_result_row" href="https://store.steampowered.com/app/123/"><span class="title">Demo</span>-100%</a>""").Any(), "Steam demos excluded");
        var copy = Path.Combine(Disk.Home, "Profiles", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(copy);
        File.WriteAllText(Path.Combine(copy, "Local State"), "{}");
        var copyId = Path.GetFileName(copy);
        var other = Path.Combine(Disk.Home, "Profiles", "Anonymous");
        Directory.CreateDirectory(other);
        File.WriteAllText(Path.Combine(other, "Local State"), "{}");
        string warn = "";
        Catalog.Scan(c, ref warn);
        Catalog.Scan(c, ref warn);
        Check(c.Accounts.Count == 4 && c.Accounts.Count(x => x.Store == "Unassigned") == 2 && c.Accounts.Any(x => x.Name == "No Name"), "Unknown folders, idempotent scan");
        File.WriteAllText(Path.Combine(Disk.Home, "accounts.xml"), "<ArrayOfSlot><Slot><Id>" + copyId + "</Id><Name>Test</Name><Store>Steam</Store></Slot></ArrayOfSlot>");
        c.Accounts.RemoveAll(x => x.Store == "Unassigned");
        c.Hidden.Add(other);
        Catalog.Scan(c, ref warn);
        Check(c.Accounts.Count == 3 && c.Accounts.Last().Store == "Steam" && c.Accounts.Last().Name == "Test", "Original XML and ignored profiles");
        Check(Deals.Rows("""<a href="https://store.steampowered.com/app/1234/demo/" class="search_result_row ds_collapse_flag"><span class="title">Game</span><div>-100%</div></a>""").Single().Link.EndsWith("/1234/"), "Steam 100% result");
        Disk.Save(c);
        var w = new MainWindow(true);
        w.Show();
        w.UpdateLayout();
        void Snap(string name)
        {
            w.UpdateLayout();
            var visual = (FrameworkElement)w.Content;
            var bmp = new RenderTargetBitmap((int)visual.ActualWidth, (int)visual.ActualHeight, 96, 96, PixelFormats.Pbgra32);
            bmp.Render(visual);
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(bmp));
            using var stream = File.Create(name + ".png");
            png.Save(stream);
        }
        w.page = "Accounts";
        w.Draw();
        Snap("accounts");
        w.Edit(w.cfg.Accounts[0]);
        w.Remove(w.cfg.Accounts[0]);
        w.page = "Settings";
        w.Draw();
        Snap("settings");
        w.cfg.Accounts.RemoveAll(account => account.Store == "Unassigned");
        w.cfg.Accounts[1].Store = "Steam";
        w.cfg.Accounts[2].Name = "Atlas";
        w.page = "Home";
        w.offers["Epic"] = [epic with { Title = "Lighthouse Valley", Art = "", Until = DateTimeOffset.Now.AddHours(19) }];
        w.offers["Steam"] = [steam with { Title = "The Last Outpost", Until = DateTimeOffset.Now.AddHours(38), Link = "https://store.steampowered.com/app/1234/" }];
        w.message["Epic"] = "Test data";
        w.message["Steam"] = "Test data";
        w.Draw();
        Snap("games");
        Check(w.IsLoaded, "WPF screens and account dialogs");
        w.Close();
    }
}
