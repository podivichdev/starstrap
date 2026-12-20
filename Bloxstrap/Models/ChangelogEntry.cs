namespace Bloxstrap.Models
{
    public class ChangelogEntry
    {
        public string Version { get; set; } = "";

        public List<string> Changes { get; set; } = new();
    }
}
