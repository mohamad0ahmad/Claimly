using System.Net.Http;
using System.Text.Json.Nodes;
using System.Globalization;

record Deal(string Store, string Title, string Link, string Art, string End, string Source, DateTimeOffset? Until = null);
record OfferResult(List<Deal> Items, string MissingSource = null);

static class Deals
{
    public static HttpClient Web = new(new HttpClientHandler { AutomaticDecompression = System.Net.DecompressionMethods.All }) { Timeout = TimeSpan.FromSeconds(14), MaxResponseContentBufferSize = 8000000 };
    static Deals()
    {
        var version = typeof(Deals).Assembly.GetName().Version.ToString(3);
        Web.DefaultRequestHeaders.UserAgent.ParseAdd($"Claimly/{version}");
    }
    static string Val(JsonNode n, string k) => n?[k]?.ToString() ?? "";
    public static IEnumerable<Deal> Epic(string json)
    {
        var items = JsonNode.Parse(json)["data"]["Catalog"]["searchStore"]["elements"].AsArray();
        foreach (var g in items)
        {
            var price = g["price"]?["totalPrice"];
            if (Val(price, "discountPrice") != "0" || Val(g, "offerType") == "ADD_ON")
                continue;
            var promos = g["promotions"]?["promotionalOffers"]?.AsArray();
            if (promos == null)
                continue;
            foreach (var p in promos.SelectMany(x => x["promotionalOffers"].AsArray()))
            {
                if (!DateTimeOffset.TryParse(Val(p, "endDate"), out var end) || end <= DateTimeOffset.Now || !DateTimeOffset.TryParse(Val(p, "startDate"), out var start) || start > DateTimeOffset.Now)
                    continue;
                if (Val(p["discountSetting"], "discountPercentage") is not ("" or "0") && Val(price, "originalPrice") == "0")
                    continue;
                var slug = Val(g["offerMappings"]?.AsArray().FirstOrDefault(), "pageSlug");
                if (slug == "")
                    slug = Val(g["catalogNs"]?["mappings"]?.AsArray().FirstOrDefault(), "pageSlug");
                if (slug == "")
                    slug = Val(g, "productSlug").Split('/')[0];
                if (slug.EndsWith("/home"))
                    slug = slug[..^5];
                if (!Regex.IsMatch(slug, @"^[\w-]+$"))
                    continue;
                var img = g["keyImages"]?.AsArray().OrderByDescending(x => Val(x, "type") == "OfferImageWide").FirstOrDefault();
                yield return new("Epic", Val(g, "title"), Disk.Url("Epic", "https://store.epicgames.com/en-US/p/" + slug), Val(img, "url"), end.ToLocalTime().ToString("dd MMM yyyy • HH:mm") + " local", "Epic Games", end);
                break;
            }
        }
    }
    public static IEnumerable<Deal> Steam(string json)
    {
        if (string.IsNullOrWhiteSpace(json) || json.Contains("No active giveaways", StringComparison.OrdinalIgnoreCase))
            yield break;
        foreach (var g in JsonNode.Parse(json).AsArray())
        {
            string t = Val(g, "title"), end = Val(g, "end_date");
            if (Val(g, "type") != "Game" || !Val(g, "platforms").Contains("Steam", StringComparison.OrdinalIgnoreCase) || Regex.IsMatch(t, @"\b(DLC|beta|weekend|demo|keys?|trial)\b", RegexOptions.IgnoreCase) || Val(g, "status") != "Active")
                continue;
            if (DateTime.TryParse(end, CultureInfo.InvariantCulture, DateTimeStyles.None, out var when))
            {
                if (when.Date < DateTime.UtcNow.Date.AddDays(-1))
                    continue;
                end = when.ToString("dd MMM yyyy • HH:mm") + " (source time)";
            }
            else
                end = "Not announced";
            string title = Regex.Replace(t, @"\s*(?:\(Steam\)|Steam Giveaway|Giveaway|Free Game|[-–] Free to Keep)\s*$", "", RegexOptions.IgnoreCase);
            title = Regex.Replace(title, @"\s*\(Steam\)\s*$", "", RegexOptions.IgnoreCase).Trim();
            if (title != "")
                yield return new("Steam", title, "", Val(g, "image"), end, "GamerPower", when == default ? null : new DateTimeOffset(when, TimeSpan.Zero));
        }
    }
    static string Normalize(string s) => Regex.Replace(s.ToLowerInvariant(), @"[^\p{L}\p{N}]", "");
    public static async Task<Deal> Find(Deal d)
    {
        try
        {
            var data = await Web.GetStringAsync("https://store.steampowered.com/api/storesearch/?l=english&term=" + Uri.EscapeDataString(d.Title));
            foreach (var item in JsonNode.Parse(data)["items"].AsArray())
                if (Normalize(Val(item, "name")) == Normalize(d.Title) && int.TryParse(Val(item, "id"), out var id) && id > 0)
                    return d with
                    {
                        Link = "https://store.steampowered.com/app/" + id + "/"
                    };
        }
        catch { }
        return d;
    }

    const string epicBase = "https://store-site-backend-static.ak.epicgames.com/freeGamesPromotions";
    public static async Task<OfferResult> Load(string store)
    {
        if (store == "Epic")
        {
            string country = RegionInfo.CurrentRegion.TwoLetterISORegionName;
            if (!Regex.IsMatch(country, "^[A-Z]{2}$"))
                country = "US";
            Exception issue = null;
            bool valid = false;
            foreach (var url in new[] { epicBase + "?locale=en-US&country=" + country + "&allowCountries=" + country, epicBase })
            {
                try
                {
                    var items = Epic(await Web.GetStringAsync(url)).DistinctBy(x => x.Link).ToList();
                    valid = true;
                    if (items.Count > 0)
                        return new OfferResult(items);
                }
                catch (Exception e) { issue = e; }
            }
            if (!valid)
                throw issue;
            return new OfferResult([]);
        }

        return await CombineSteam(SteamDirect(), SteamFeed());
    }

    internal static async Task<OfferResult> CombineSteam(Task<List<Deal>> steam, Task<List<Deal>> gp)
    {
        try
        {
            await Task.WhenAll(steam, gp);
        }
        catch (Exception error)
        {
            if (!steam.IsCompletedSuccessfully && !gp.IsCompletedSuccessfully)
                throw new HttpRequestException("Steam and GamerPower unavailable", error);
        }
        if (!gp.IsCompletedSuccessfully)
            return new OfferResult(steam.Result, "GamerPower");

        var results = steam.IsCompletedSuccessfully ? steam.Result : new List<Deal>();
        foreach (var deal in gp.Result)
        {
            int i = results.FindIndex(x => x.Link == deal.Link || Normalize(x.Title) == Normalize(deal.Title));
            if (i < 0)
                results.Add(deal.Link == "" ? deal with
                {
                    Link = "https://store.steampowered.com/search/?term=" + Uri.EscapeDataString(deal.Title)
                } : deal);
            else if (deal.Until != null && results[i].Until == null)
                results[i] = results[i] with
                {
                    End = deal.End,
                    Until = deal.Until,
                    Source = deal.Source
                };
        }
        return new OfferResult(results, steam.IsCompletedSuccessfully ? null : "Steam Store");
    }
    static async Task<List<Deal>> SteamFeed()
    {
        var raw = await Web.GetStringAsync("https://www.gamerpower.com/api/giveaways?platform=steam&type=game");
        var data = Steam(raw).Where(x => x.Until == null || x.Until > DateTimeOffset.Now).DistinctBy(x => x.Title).Take(10);
        return (await Task.WhenAll(data.Select(Find))).ToList();
    }
    public static IEnumerable<Deal> Rows(string html)
    {
        foreach (Match m in Regex.Matches(html, @"<a\b[^>]*\bsearch_result_row\b[\s\S]*?</a>", RegexOptions.IgnoreCase, TimeSpan.FromSeconds(2)))
        {
            string row = m.Value;
            if (!row.Contains("-100%") && !row.Contains("data-discount=\"100\""))
                continue;
            string id = Regex.Match(row, @"store\.steampowered\.com/app/(\d+)").Groups[1].Value;
            string title = System.Net.WebUtility.HtmlDecode(Regex.Match(row, "<span[^>]*class=\"title\"[^>]*>(.*?)</span>").Groups[1].Value);
            if (id == "" || title == "" || Regex.IsMatch(title, @"\b(DLC|demo|weekend|trial)\b", RegexOptions.IgnoreCase))
                continue;
            yield return new("Steam", title, "https://store.steampowered.com/app/" + id + "/", "https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/" + id + "/header.jpg", "Check store", "Steam");
        }
    }
    static async Task<List<Deal>> SteamDirect()
    {
        string body = await Web.GetStringAsync("https://store.steampowered.com/search/results/?query&start=0&count=50&specials=1&maxprice=free&category1=998&infinite=1&l=english");
        var html = JsonNode.Parse(body)["results_html"]?.ToString() ?? throw new Exception("Unexpected Steam response");
        return (await Task.WhenAll(Rows(html).DistinctBy(x => x.Link).Take(10).Select(Details))).ToList();
    }
    static async Task<Deal> Details(Deal d)
    {
        try
        {
            var html = await Web.GetStringAsync(d.Link + "?l=english");
            var match = Regex.Match(html, @"(?:Free to keep|Add to Account|game_purchase_discount)[\s\S]{0,2800}?(?:data-discount-end-date|data-timestamp|data-timeend|data-endtime)\D{1,5}(\d{10})\b", RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1));
            if (match.Success)
                return d with
                {
                    Until = DateTimeOffset.FromUnixTimeSeconds(long.Parse(match.Groups[1].Value))
                };
            string hint = System.Net.WebUtility.HtmlDecode(Regex.Replace(html, "<[^>]+>", " "));
            var until = Regex.Match(hint, @"(?:Free to keep|add it to your account)[^\r\n]{0,120}?(?:before|until)\s+([^!\r\n]{4,60})!", RegexOptions.IgnoreCase);
            if (until.Success)
                return d with
                {
                    End = until.Groups[1].Value.Trim()
                };
        }
        catch { }
        return d;
    }
}
