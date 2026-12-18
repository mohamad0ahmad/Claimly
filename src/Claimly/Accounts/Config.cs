public class Config
{
    public List<string> Hidden { get; set; } = new(); public int Version { get; set; } = 2;
    public string Default { get; set; } = "Brave";
    public string Root { get; set; } = Path.Combine(Disk.Home, "Profiles");
    public List<Account> Accounts { get; set; } = new();
}
