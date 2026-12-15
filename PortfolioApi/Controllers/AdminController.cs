using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using PortfolioApi.Data;
using PortfolioApi.DTOs;
using PortfolioApi.Models;
using PortfolioApi.Security;
using PortfolioApi.Services;

namespace PortfolioApi.Controllers;

[ApiController]
[Route("api/admin")]
[AdminApiKey]
[EnableRateLimiting("admin")]
public class AdminController(
    PortfolioDbContext db,
    IEmailDeliveryService emailDelivery,
    IConfiguration configuration,
    ILogger<AdminController> logger) : ControllerBase
{
    [HttpGet("newsletter-campaign/preview")]
    public async Task<ActionResult<NewsletterCampaignPreviewResponse>> GetNewsletterCampaignPreview(CancellationToken ct)
    {
        var recipientCount = await db.NewsletterSubscribers.CountAsync(x => x.IsActive, ct);
        return Ok(new NewsletterCampaignPreviewResponse(recipientCount, emailDelivery.IsConfigured));
    }

    [HttpGet("newsletter-campaign/drafts")]
    public async Task<ActionResult<IReadOnlyList<NewsletterCampaignDraftSummary>>> GetCampaignDrafts(CancellationToken ct)
    {
        var drafts = await db.NewsletterCampaignDrafts.AsNoTracking()
            .OrderByDescending(x => x.UpdatedAtUtc)
            .Select(x => new NewsletterCampaignDraftSummary(
                x.Id, x.Subject, x.UpdatedAtUtc, x.TestSentAtUtc != null, x.BroadcastSentAtUtc != null))
            .ToListAsync(ct);
        return Ok(drafts);
    }

    [HttpGet("newsletter-campaign/drafts/{id:int}")]
    public async Task<ActionResult<NewsletterCampaignDraft>> GetCampaignDraft(int id, CancellationToken ct)
    {
        var draft = await db.NewsletterCampaignDrafts.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        return draft is null ? NotFound() : Ok(draft);
    }

    [HttpPost("newsletter-campaign/drafts")]
    public async Task<ActionResult<NewsletterCampaignDraft>> CreateCampaignDraft(
        [FromBody] NewsletterCampaignDraftRequest request,
        CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var draft = new NewsletterCampaignDraft
        {
            Subject = request.Subject.Trim(),
            Content = request.Content.Trim(),
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        db.NewsletterCampaignDrafts.Add(draft);
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(GetCampaignDraft), new { id = draft.Id }, draft);
    }

    [HttpPut("newsletter-campaign/drafts/{id:int}")]
    public async Task<ActionResult<NewsletterCampaignDraft>> UpdateCampaignDraft(
        int id,
        [FromBody] NewsletterCampaignDraftRequest request,
        CancellationToken ct)
    {
        var draft = await db.NewsletterCampaignDrafts.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (draft is null) return NotFound();

        draft.Subject = request.Subject.Trim();
        draft.Content = request.Content.Trim();
        draft.UpdatedAtUtc = DateTime.UtcNow;
        draft.TestSentAtUtc = null;
        draft.BroadcastSentAtUtc = null;
        await db.SaveChangesAsync(ct);
        return Ok(draft);
    }

    [HttpDelete("newsletter-campaign/drafts/{id:int}")]
    public async Task<IActionResult> DeleteCampaignDraft(int id, CancellationToken ct)
    {
        var draft = await db.NewsletterCampaignDrafts.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (draft is null) return NotFound();
        if (await db.NewsletterCampaignSends.AnyAsync(x => x.DraftId == id && x.Status == "Sending", ct))
        {
            return Conflict(new { error = "This draft has a campaign in progress and cannot be deleted yet." });
        }

        db.NewsletterCampaignDrafts.Remove(draft);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpPost("newsletter-campaign/drafts/{id:int}/test")]
    public async Task<IActionResult> SendCampaignTest(
        int id,
        [FromBody] SendNewsletterTestRequest request,
        CancellationToken ct)
    {
        if (!emailDelivery.IsConfigured)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { error = "Email sending is not configured on the server." });
        }
        if (request.RequestId == Guid.Empty) return BadRequest(new { error = "A test request ID is required." });

        var draft = await db.NewsletterCampaignDrafts.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (draft is null) return NotFound();
        if (draft.BroadcastSentAtUtc is not null) return Conflict(new { error = "This draft has already been broadcast. Save it again before sending another test." });

        try
        {
            await emailDelivery.SendTestEmailAsync(draft.Subject, draft.Content, request.RequestId, ct);
        }
        catch (Exception ex) when (ex is ResendApiException or HttpRequestException or InvalidOperationException)
        {
            logger.LogError("Resend test email failed for draft {DraftId} ({ErrorType}).", draft.Id, ex.GetType().Name);
            return StatusCode(StatusCodes.Status502BadGateway, new { error = "Resend did not accept the test email." });
        }

        draft.TestSentAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return Ok(new { sent = true, recipient = "contact@ibrahimtarek.dev", testSentAtUtc = draft.TestSentAtUtc });
    }

    [HttpPost("newsletter-campaign/drafts/{id:int}/send")]
    public async Task<ActionResult<NewsletterCampaignSendResult>> SendCampaign(
        int id,
        [FromBody] SendNewsletterCampaignRequest request,
        CancellationToken ct)
    {
        if (!emailDelivery.IsConfigured)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { error = "Email sending is not configured on the server." });
        }
        if (request.CampaignId == Guid.Empty) return BadRequest(new { error = "A campaign ID is required." });

        var priorSend = await db.NewsletterCampaignSends.AsNoTracking()
            .FirstOrDefaultAsync(x => x.CampaignId == request.CampaignId, ct);
        if (priorSend is not null)
        {
            if (priorSend.DraftId != id) return Conflict(new { error = "This campaign ID was already used for another draft." });
            if (priorSend.Status == "Sending") return Conflict(new { error = "This campaign is already being processed; it will not be sent twice." });
            return Ok(ToSendResult(priorSend, alreadyProcessed: true));
        }

        var draft = await db.NewsletterCampaignDrafts.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (draft is null) return NotFound();
        if (draft.TestSentAtUtc is null || draft.TestSentAtUtc < draft.UpdatedAtUtc)
        {
            return Conflict(new { error = "Save the draft and send a fresh test email before broadcasting." });
        }
        if (draft.BroadcastSentAtUtc is not null)
        {
            return Conflict(new { error = "This draft was already broadcast. Save it again and send a new test before another broadcast." });
        }

        var recipientCount = await db.NewsletterSubscribers.CountAsync(x => x.IsActive, ct);
        if (recipientCount != request.ExpectedRecipientCount)
        {
            return Conflict(new
            {
                error = "The active subscriber count changed. Refresh the count before sending.",
                recipientCount
            });
        }
        if (recipientCount == 0) return BadRequest(new { error = "There are no active newsletter subscribers." });

        var subscribers = await db.NewsletterSubscribers.AsNoTracking()
            .Where(x => x.IsActive)
            .OrderBy(x => x.Id)
            .Select(x => new { x.Id, x.Email })
            .ToListAsync(ct);

        var history = new NewsletterCampaignSend
        {
            CampaignId = request.CampaignId,
            DraftId = draft.Id,
            Subject = draft.Subject,
            SentAtUtc = DateTime.UtcNow,
            RecipientCount = recipientCount,
            Status = "Sending"
        };
        draft.BroadcastSentAtUtc = DateTime.UtcNow;
        db.NewsletterCampaignSends.Add(history);
        await db.SaveChangesAsync(ct);

        var publicApiBase = (configuration["Resend:PublicApiBaseUrl"]
            ?? "https://ibrahimtarek-api.runasp.net").TrimEnd('/');
        for (var recipientIndex = 0; recipientIndex < subscribers.Count; recipientIndex++)
        {
            var subscriber = subscribers[recipientIndex];
            var signature = emailDelivery.CreateUnsubscribeSignature(subscriber.Id);
            var unsubscribeUrl = $"{publicApiBase}/api/leads/unsubscribe/{subscriber.Id}/{signature}";
            var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["List-Unsubscribe"] = $"<{unsubscribeUrl}>",
                ["List-Unsubscribe-Post"] = "List-Unsubscribe=One-Click"
            };
            var html = EmailTemplateRenderer.Campaign(draft.Subject, draft.Content, unsubscribeUrl);
            var text = $"{draft.Subject}\n\n{draft.Content}\n\nUnsubscribe from newsletter: {unsubscribeUrl}";
            var message = new ResendEmail(subscriber.Email, draft.Subject, html, text, headers);

            try
            {
                await emailDelivery.SendEmailAsync(message, $"newsletter-{request.CampaignId:N}-{subscriber.Id}", ct);
                history.SuccessCount++;
            }
            catch (Exception ex) when (ex is ResendApiException or HttpRequestException or InvalidOperationException)
            {
                history.FailureCount++;
                logger.LogError("Resend campaign {CampaignId} recipient {RecipientNumber} failed ({ErrorType}).",
                    request.CampaignId, recipientIndex + 1, ex.GetType().Name);
            }

            await db.SaveChangesAsync(ct);
        }

        history.Status = history.FailureCount == 0 ? "Sent" : history.SuccessCount == 0 ? "Failed" : "Partial";
        await db.SaveChangesAsync(ct);
        return Ok(ToSendResult(history));
    }

    [HttpGet("newsletter-campaign/history")]
    public async Task<ActionResult<IReadOnlyList<NewsletterCampaignSend>>> GetCampaignHistory(CancellationToken ct)
    {
        var history = await db.NewsletterCampaignSends.AsNoTracking()
            .OrderByDescending(x => x.SentAtUtc)
            .Take(100)
            .ToListAsync(ct);
        return Ok(history);
    }

    private static NewsletterCampaignSendResult ToSendResult(NewsletterCampaignSend history, bool alreadyProcessed = false) =>
        new(history.CampaignId, history.RecipientCount, history.SuccessCount, history.FailureCount, history.Status, alreadyProcessed);

    [HttpGet("summary")]
    public async Task<ActionResult<AdminSummaryResponse>> GetSummary(CancellationToken ct)
    {
        var contactsTotal = await db.ContactMessages.CountAsync(ct);
        var contactsNew = await db.ContactMessages.CountAsync(x => x.Status == LeadStatuses.New, ct);

        var waitlistTotal = await db.CourseWaitlistEntries.CountAsync(ct);
        var waitlistNew = await db.CourseWaitlistEntries.CountAsync(x => x.Status == LeadStatuses.New, ct);

        var newsletterTotal = await db.NewsletterSubscribers.CountAsync(ct);
        var newsletterActive = await db.NewsletterSubscribers.CountAsync(x => x.IsActive, ct);

        var maintenanceTotal = await db.MaintenanceInquiries.CountAsync(ct);
        var maintenanceNew = await db.MaintenanceInquiries.CountAsync(x => x.Status == LeadStatuses.New, ct);

        return Ok(new AdminSummaryResponse(
            contactsTotal,
            contactsNew,
            waitlistTotal,
            waitlistNew,
            newsletterTotal,
            newsletterActive,
            maintenanceTotal,
            maintenanceNew,
            DateTime.UtcNow));
    }

    [HttpGet("contacts")]
    public async Task<ActionResult<IReadOnlyList<ContactMessage>>> GetContacts([FromQuery] string? status, CancellationToken ct)
    {
        var query = db.ContactMessages.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(x => x.Status == status);
        }

        var items = await query.OrderByDescending(x => x.CreatedAtUtc).ToListAsync(ct);
        return Ok(items);
    }

    [HttpGet("waitlist")]
    public async Task<ActionResult<IReadOnlyList<CourseWaitlistEntry>>> GetWaitlist([FromQuery] string? status, CancellationToken ct)
    {
        var query = db.CourseWaitlistEntries.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(x => x.Status == status);
        }

        var items = await query.OrderByDescending(x => x.CreatedAtUtc).ToListAsync(ct);
        return Ok(items);
    }

    [HttpGet("newsletter")]
    public async Task<ActionResult<IReadOnlyList<NewsletterSubscriber>>> GetNewsletter([FromQuery] bool? active, CancellationToken ct)
    {
        var query = db.NewsletterSubscribers.AsNoTracking();
        if (active.HasValue)
        {
            query = query.Where(x => x.IsActive == active.Value);
        }

        var items = await query.OrderByDescending(x => x.SubscribedAtUtc).ToListAsync(ct);
        return Ok(items);
    }

    [HttpGet("maintenance")]
    public async Task<ActionResult<IReadOnlyList<MaintenanceInquiry>>> GetMaintenance([FromQuery] string? status, CancellationToken ct)
    {
        var query = db.MaintenanceInquiries.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(x => x.Status == status);
        }

        var items = await query.OrderByDescending(x => x.CreatedAtUtc).ToListAsync(ct);
        return Ok(items);
    }

    [HttpPatch("leads/{type}/{id:int}/status")]
    public async Task<IActionResult> UpdateLeadStatus(
        string type,
        int id,
        [FromBody] UpdateLeadStatusRequest request,
        CancellationToken ct)
    {
        var normalizedType = type.Trim().ToLowerInvariant();

        switch (normalizedType)
        {
            case "contact":
            case "contacts":
            {
                if (!LeadStatuses.IsValid(request.Status))
                {
                    return BadRequest(new { error = "Status must be 'New', 'Contacted', or 'Archived'." });
                }

                var item = await db.ContactMessages.FindAsync([id], ct);
                if (item is null) return NotFound();

                item.Status = LeadStatuses.Normalize(request.Status);
                await db.SaveChangesAsync(ct);
                return Ok(item);
            }

            case "waitlist":
            {
                if (!LeadStatuses.IsValid(request.Status))
                {
                    return BadRequest(new { error = "Status must be 'New', 'Contacted', or 'Archived'." });
                }

                var item = await db.CourseWaitlistEntries.FindAsync([id], ct);
                if (item is null) return NotFound();

                item.Status = LeadStatuses.Normalize(request.Status);
                await db.SaveChangesAsync(ct);
                return Ok(item);
            }

            case "maintenance":
            {
                if (!LeadStatuses.IsValid(request.Status))
                {
                    return BadRequest(new { error = "Status must be 'New', 'Contacted', or 'Archived'." });
                }

                var item = await db.MaintenanceInquiries.FindAsync([id], ct);
                if (item is null) return NotFound();

                item.Status = LeadStatuses.Normalize(request.Status);
                await db.SaveChangesAsync(ct);
                return Ok(item);
            }

            case "newsletter":
            {
                var statusValue = request.Status.Trim();
                bool? isActive = statusValue.ToLowerInvariant() switch
                {
                    "active" or "true" => true,
                    "unsubscribed" or "inactive" or "archived" or "false" => false,
                    _ => null
                };

                if (isActive is null)
                {
                    return BadRequest(new { error = "Newsletter status must be 'Active' or 'Unsubscribed'." });
                }

                var item = await db.NewsletterSubscribers.FindAsync([id], ct);
                if (item is null) return NotFound();

                item.IsActive = isActive.Value;
                await db.SaveChangesAsync(ct);
                return Ok(item);
            }

            default:
                return BadRequest(new { error = "Invalid lead type. Expected 'contacts', 'waitlist', 'newsletter', or 'maintenance'." });
        }
    }

    [HttpDelete("leads/{type}/{id:int}")]
    public async Task<IActionResult> DeleteLead(string type, int id, CancellationToken ct)
    {
        var normalizedType = type.Trim().ToLowerInvariant();

        switch (normalizedType)
        {
            case "contact":
            case "contacts":
            {
                var item = await db.ContactMessages.FindAsync([id], ct);
                if (item is null) return NotFound();
                db.ContactMessages.Remove(item);
                await db.SaveChangesAsync(ct);
                return NoContent();
            }

            case "waitlist":
            {
                var item = await db.CourseWaitlistEntries.FindAsync([id], ct);
                if (item is null) return NotFound();
                db.CourseWaitlistEntries.Remove(item);
                await db.SaveChangesAsync(ct);
                return NoContent();
            }

            case "newsletter":
            {
                var item = await db.NewsletterSubscribers.FindAsync([id], ct);
                if (item is null) return NotFound();
                db.NewsletterSubscribers.Remove(item);
                await db.SaveChangesAsync(ct);
                return NoContent();
            }

            case "maintenance":
            {
                var item = await db.MaintenanceInquiries.FindAsync([id], ct);
                if (item is null) return NotFound();
                db.MaintenanceInquiries.Remove(item);
                await db.SaveChangesAsync(ct);
                return NoContent();
            }

            default:
                return BadRequest(new { error = "Invalid lead type. Expected 'contacts', 'waitlist', 'newsletter', or 'maintenance'." });
        }
    }
}
