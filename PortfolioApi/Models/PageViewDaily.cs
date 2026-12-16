namespace PortfolioApi.Models;

public sealed class PageViewDaily
{
    public int Id { get; set; }
    public string Route { get; set; } = "/";
    public DateOnly DateUtc { get; set; }
    public int Views { get; set; }
}
