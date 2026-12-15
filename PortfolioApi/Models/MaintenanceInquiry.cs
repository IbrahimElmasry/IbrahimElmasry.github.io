namespace PortfolioApi.Models;

public class MaintenanceInquiry
{
    public int Id { get; set; }
    public string Plan { get; set; } = "Quarterly";
    public string WebsiteUrl { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public string Status { get; set; } = LeadStatuses.New;
}
