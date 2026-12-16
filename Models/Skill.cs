namespace PortfolioApp.Models;

public sealed class Skill
{
    public string Category { get; set; } = "";
    public string Name { get; set; } = "";
    public bool Published { get; set; } = true;
    public int SortOrder { get; set; }
}
