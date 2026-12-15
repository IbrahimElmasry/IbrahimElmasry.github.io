namespace PortfolioApp.Models;

public sealed class ArticleItem
{
    public string Slug { get; set; } = "";
    public string File { get; set; } = "";
    public string Title { get; set; } = "";
    public string Date { get; set; } = "";
    public string Category { get; set; } = "";
    public string Description { get; set; } = "";
    public string Cover { get; set; } = "";
    public string ReadingTime { get; set; } = "";
    public bool Draft { get; set; }
    public string HtmlContent { get; set; } = "";

    public DateTime SortDate => DateTime.TryParse(Date, out var dt) ? dt : DateTime.MinValue;
}
