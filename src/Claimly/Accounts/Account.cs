public class Account
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "";
    public string Store { get; set; } = "Epic";
    public string Browser { get; set; } = "";
    public string Group { get; set; } = "";
    public string Email { get; set; } = "";
    public string Photo { get; set; } = "";
    public string Color { get; set; } = "#49DCC0";
    public Dictionary<string, string> Paths { get; set; } = new();
    public string Active => Paths.GetValueOrDefault(Browser, "");
}
