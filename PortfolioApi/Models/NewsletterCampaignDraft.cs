namespace PortfolioApi.Models;

public class NewsletterCampaignDraft
{
    public int Id { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? TestSentAtUtc { get; set; }
    public DateTime? BroadcastSentAtUtc { get; set; }
}
