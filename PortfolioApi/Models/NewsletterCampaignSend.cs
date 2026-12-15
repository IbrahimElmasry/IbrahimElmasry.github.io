namespace PortfolioApi.Models;

public class NewsletterCampaignSend
{
    public int Id { get; set; }
    public Guid CampaignId { get; set; }
    public int DraftId { get; set; }
    public string Subject { get; set; } = string.Empty;
    public DateTime SentAtUtc { get; set; } = DateTime.UtcNow;
    public int RecipientCount { get; set; }
    public int SuccessCount { get; set; }
    public int FailureCount { get; set; }
    public string Status { get; set; } = "Sending";
}
