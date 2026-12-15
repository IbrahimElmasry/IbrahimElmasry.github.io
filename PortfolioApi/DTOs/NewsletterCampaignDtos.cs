using System.ComponentModel.DataAnnotations;

namespace PortfolioApi.DTOs;

public sealed record NewsletterCampaignPreviewResponse(int RecipientCount, bool EmailConfigured);

public sealed class NewsletterCampaignDraftRequest
{
    [Required, StringLength(180, MinimumLength = 1), RegularExpression("^[^\\r\\n]+$")]
    public string Subject { get; set; } = string.Empty;

    [Required, StringLength(10000, MinimumLength = 1)]
    public string Content { get; set; } = string.Empty;
}

public sealed class SendNewsletterCampaignRequest
{
    [Range(1, int.MaxValue)]
    public int ExpectedRecipientCount { get; set; }

    [Required]
    public Guid CampaignId { get; set; }
}

public sealed class SendNewsletterTestRequest
{
    [Required]
    public Guid RequestId { get; set; }
}

public sealed record NewsletterCampaignDraftSummary(
    int Id,
    string Subject,
    DateTime UpdatedAtUtc,
    bool TestSent,
    bool AlreadyBroadcast);

public sealed record NewsletterCampaignSendResult(
    Guid CampaignId,
    int RecipientCount,
    int SuccessCount,
    int FailureCount,
    string Status,
    bool AlreadyProcessed = false);
