namespace PortfolioApi.Models;

public sealed class SiteContentDocument
{
    public string Key { get; set; } = "";
    public string ContentType { get; set; } = "application/json";
    public string Content { get; set; } = "";
    public DateTime UpdatedAtUtc { get; set; }
}
