using System.Xml.Linq;
static class Catalog
{
    public static string Previous => Path.Combine(Path.GetDirectoryName(Disk.Home), "ClaimlyV2");
    static string LocalRoot => Path.Combine(Disk.Home, "Profiles");
    static string PriorRoot => Path.Combine(Previous, "Profiles");
    static bool Eq(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    public static Config Load(out string warning)
    {
        warning = "";
        Config cfg;
        if (File.Exists(Disk.FileName))
            cfg = Disk.Read(Disk.FileName);
        else
        {
            cfg = new Config { Default = Disk.Installed.Keys.FirstOrDefault() ?? "Brave" };
            var prior = Path.Combine(Previous, "settings.json");
            if (File.Exists(prior))
                try
                {
                    cfg = Disk.Read(prior);
                }
                catch { warning = "Could not read previous settings. Original files kept."; }
            if (Eq(cfg.Root, PriorRoot))
                cfg.Root = LocalRoot;
        }
        Scan(cfg, ref warning);
        return cfg;
    }
    static bool Profile(string p) => File.Exists(Path.Combine(p, "Local State")) || File.Exists(Path.Combine(p, "prefs.js")) || File.Exists(Path.Combine(p, ".claimly-v2"));
    static IEnumerable<string> Folders(string root)
    {
        if (!Directory.Exists(root))
            yield break;
        var options = new EnumerationOptions { IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint };
        foreach (var p in Directory.EnumerateDirectories(root, "*", options))
        {
            if (Profile(p))
            {
                yield return p;
                continue;
            }
            foreach (var child in Directory.EnumerateDirectories(p, "*", options))
            {
                if (Profile(child))
                    yield return child;
            }
        }
    }
    public static void Scan(Config cfg, ref string warning)
    {
        var tags = new Dictionary<string, (string name, string shop)>(StringComparer.OrdinalIgnoreCase);
        foreach (var source in new[] { Disk.Home, Previous, LocalRoot, PriorRoot })
        {
            string file = Path.Combine(source, "accounts.xml");
            if (!File.Exists(file))
                continue;
            try
            {
                foreach (var s in XDocument.Load(file).Root.Elements("Slot"))
                {
                    if (Guid.TryParse((string)s.Element("Id"), out var id))
                        tags.TryAdd(id.ToString("N"), ((string)s.Element("Name"), (string)s.Element("Store")));
                }
            }
            catch { warning = "Some labels could not be read. Check accounts.xml."; }
        }
        var roots = new[] { LocalRoot, cfg.Root, PriorRoot }.Distinct(StringComparer.OrdinalIgnoreCase);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var hidden = cfg.Hidden.ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var root in roots)
            try
            {
                foreach (var path in Folders(root))
                {
                    string leaf = Path.GetFileName(path), parent = Path.GetFileName(Path.GetDirectoryName(path));
                    bool uuid = Guid.TryParse(leaf, out var id);
                    string key = uuid ? id.ToString("N") : leaf;
                    string browser = File.Exists(Path.Combine(path, "prefs.js")) ? "Firefox" : parent is "Brave" or "Edge" or "Chrome" or "Firefox" ? parent : "Brave";
                    if (uuid && !seen.Add(browser + key))
                        continue;
                    if (hidden.Contains(path))
                        continue;
                    var match = cfg.Accounts.FirstOrDefault(a => a.Paths.TryGetValue(browser, out var existing) && (Eq(existing, path) || (uuid && Eq(Path.GetFileName(existing), leaf) && (!Directory.Exists(existing) || existing.StartsWith(PriorRoot + "\\", StringComparison.OrdinalIgnoreCase)))));
                    if (match != null)
                    {
                        match.Paths[browser] = path;
                        continue;
                    }
                    if (cfg.Accounts.Any(x => x.Paths.Values.Contains(path, StringComparer.OrdinalIgnoreCase)))
                        continue;
                    tags.TryGetValue(key, out var tag);
                    string shop = tag.shop is "Epic" or "Steam" ? tag.shop : "Unassigned";
                    string name = string.IsNullOrWhiteSpace(tag.name) ? "No Name" : tag.name;
                    int n = 2;
                    string label = name;
                    while (cfg.Accounts.Any(a => a.Store == shop && Eq(a.Name, label)))
                        label = name + " " + (n++);
                    var a = new Account { Name = label, Store = shop, Browser = browser, Paths = new() { { browser, path } } };
                    if (uuid && !cfg.Accounts.Any(x => Eq(x.Id, key)))
                        a.Id = key;
                    cfg.Accounts.Add(a);
                }
            }
            catch (Exception e) { warning = "Profile scan: " + e.Message; }
    }
}
