namespace PortfolioApp.Models;

public sealed class CourseTrack
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public string TitleAr { get; set; } = "";
    public string Summary { get; set; } = "";
    public string SummaryAr { get; set; } = "";
    public string[] Tags { get; set; } = [];
    public bool Published { get; set; } = true;
    public int SortOrder { get; set; }
}
