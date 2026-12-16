namespace PortfolioApp.Models;

public sealed class Testimonial
{
    public string Author { get; set; } = "";
    public string Role { get; set; } = "";
    public string Company { get; set; } = "";
    public string Quote { get; set; } = "";
    public string Date { get; set; } = "";
    public string Project { get; set; } = "";
    public string SkillHighlight { get; set; } = "";
    public string Relationship { get; set; } = "";
    public string AvatarUrl { get; set; } = "";
    public bool Published { get; set; } = true;
    public int SortOrder { get; set; }
}
