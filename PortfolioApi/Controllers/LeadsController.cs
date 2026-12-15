using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using PortfolioApi.Data;
using PortfolioApi.DTOs;
using PortfolioApi.Models;
using PortfolioApi.Services;

namespace PortfolioApi.Controllers;

[ApiController]
[Route("api/leads")]
[EnableRateLimiting("leads")]
public class LeadsController(
    PortfolioDbContext db,
    IEmailDeliveryService emailDelivery,
    ILogger<LeadsController> logger) : ControllerBase
{
    [HttpPost("contact")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateContact([FromBody] CreateContactRequest request, CancellationToken ct)
    {
        var entity = new ContactMessage
        {
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = request.Email.Trim().ToLowerInvariant(),
            Phone = request.Phone.Trim(),
            PreferredContactMethod = request.PreferredContactMethod.Trim(),
            Message = request.Message.Trim(),
            CreatedAtUtc = DateTime.UtcNow,
            Status = LeadStatuses.New
        };

        db.ContactMessages.Add(entity);
        await db.SaveChangesAsync(ct);

        await NotifyLeadAsync($"contact-{entity.Id}", "contact message", $"New contact message from {entity.FirstName} {entity.LastName}",
            $"{entity.FirstName} {entity.LastName}", entity.Email, entity.Phone, entity.Message, ct);

        return StatusCode(StatusCodes.Status201Created, new
        {
            id = entity.Id,
            status = entity.Status,
            createdAtUtc = entity.CreatedAtUtc,
            message = "Message received. Ibrahim will get back to you soon."
        });
    }

    [HttpPost("waitlist")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateWaitlist([FromBody] CreateWaitlistRequest request, CancellationToken ct)
    {
        var entity = new CourseWaitlistEntry
        {
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = request.Email.Trim().ToLowerInvariant(),
            Phone = request.Phone.Trim(),
            CourseTopic = string.IsNullOrWhiteSpace(request.CourseTopic)
                ? "General"
                : request.CourseTopic.Trim(),
            CreatedAtUtc = DateTime.UtcNow,
            Status = LeadStatuses.New
        };

        db.CourseWaitlistEntries.Add(entity);
        await db.SaveChangesAsync(ct);

        await NotifyLeadAsync($"waitlist-{entity.Id}", "course waitlist signup", $"New course waitlist signup: {entity.CourseTopic}",
            $"{entity.FirstName} {entity.LastName}", entity.Email, entity.Phone, $"Course topic: {entity.CourseTopic}", ct);

        return StatusCode(StatusCodes.Status201Created, new
        {
            id = entity.Id,
            status = entity.Status,
            createdAtUtc = entity.CreatedAtUtc,
            message = "You have been added to the course waitlist."
        });
    }

    [HttpPost("newsletter")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SubscribeNewsletter([FromBody] CreateNewsletterRequest request, CancellationToken ct)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var existing = await db.NewsletterSubscribers
            .FirstOrDefaultAsync(x => x.Email == normalizedEmail, ct);

        if (existing is not null)
        {
            if (existing.IsActive)
            {
                return Ok(new
                {
                    id = existing.Id,
                    email = existing.Email,
                    alreadySubscribed = true,
                    message = "You are already subscribed to the newsletter."
                });
            }

            existing.IsActive = true;
            existing.SubscribedAtUtc = DateTime.UtcNow;
            await db.SaveChangesAsync(ct);

            await NotifyLeadAsync($"newsletter-{existing.Id}-{existing.SubscribedAtUtc.Ticks}", "newsletter signup", "New newsletter signup",
                existing.Email, existing.Email, string.Empty, "A subscriber reactivated their newsletter subscription.", ct);

            return Ok(new
            {
                id = existing.Id,
                email = existing.Email,
                reactivated = true,
                message = "Welcome back! Your newsletter subscription is active again."
            });
        }

        var subscriber = new NewsletterSubscriber
        {
            Email = normalizedEmail,
            SubscribedAtUtc = DateTime.UtcNow,
            IsActive = true
        };

        db.NewsletterSubscribers.Add(subscriber);
        await db.SaveChangesAsync(ct);

        await NotifyLeadAsync($"newsletter-{subscriber.Id}", "newsletter signup", "New newsletter signup",
            subscriber.Email, subscriber.Email, string.Empty, "A new subscriber joined the newsletter.", ct);

        return StatusCode(StatusCodes.Status201Created, new
        {
            id = subscriber.Id,
            email = subscriber.Email,
            subscribedAtUtc = subscriber.SubscribedAtUtc,
            message = "Subscribed to the newsletter."
        });
    }

    [HttpPost("maintenance")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateMaintenanceInquiry([FromBody] CreateMaintenanceRequest request, CancellationToken ct)
    {
        var entity = new MaintenanceInquiry
        {
            Plan = request.Plan.Trim(),
            WebsiteUrl = request.WebsiteUrl?.Trim() ?? string.Empty,
            Name = request.Name?.Trim() ?? string.Empty,
            Phone = request.Phone?.Trim() ?? string.Empty,
            Email = request.Email?.Trim().ToLowerInvariant() ?? string.Empty,
            CreatedAtUtc = DateTime.UtcNow,
            Status = LeadStatuses.New
        };

        db.MaintenanceInquiries.Add(entity);
        await db.SaveChangesAsync(ct);

        await NotifyLeadAsync($"maintenance-{entity.Id}", "maintenance inquiry", $"New DevCare inquiry: {entity.Plan}",
            entity.Name, entity.Email, entity.Phone,
            $"Plan: {entity.Plan}\nWebsite: {entity.WebsiteUrl}\nName: {entity.Name}\nEmail: {entity.Email}\nPhone: {entity.Phone}", ct);

        return StatusCode(StatusCodes.Status201Created, new
        {
            id = entity.Id,
            plan = entity.Plan,
            status = entity.Status,
            createdAtUtc = entity.CreatedAtUtc,
            message = "Maintenance inquiry logged."
        });
    }

    [HttpGet("unsubscribe/{subscriberId:int}/{signature}")]
    [Produces("text/html")]
    [EnableRateLimiting("unsubscribe")]
    public IActionResult GetUnsubscribePage(int subscriberId, string signature)
    {
        if (!emailDelivery.IsConfigured || !emailDelivery.VerifyUnsubscribeSignature(subscriberId, signature))
        {
            return NotFound();
        }

        var safeSignature = System.Net.WebUtility.HtmlEncode(signature);
        var html = $$"""
            <!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
            <title>Unsubscribe | Ibrahim Tarek</title>
            <body style="margin:0;background:#f3f7f5;color:#182d2c;font:16px/1.6 Arial,sans-serif;display:grid;min-height:100vh;place-items:center">
              <main style="box-sizing:border-box;width:min(92vw,560px);padding:36px;background:#fff;border:1px solid #dbe7e3;border-radius:16px;box-shadow:0 12px 36px #1232">
                <p style="margin:0;color:#d96a29;font-size:12px;font-weight:700;letter-spacing:.14em;text-transform:uppercase">Ibrahim Tarek</p>
                <h1 style="margin:12px 0;color:#183f3d">Unsubscribe from newsletter</h1>
                <p>Confirm below to stop receiving newsletter emails. This will not affect messages related to requests you submit.</p>
                <form method="post" action="/api/leads/unsubscribe/{{subscriberId}}/{{safeSignature}}">
                  <input type="hidden" name="List-Unsubscribe" value="One-Click">
                  <button style="border:0;border-radius:8px;background:#e96f2a;color:white;font-weight:700;padding:13px 20px;cursor:pointer">Unsubscribe</button>
                </form>
              </main>
            </body></html>
            """;
        return Content(html, "text/html; charset=utf-8");
    }

    [HttpPost("unsubscribe/{subscriberId:int}/{signature}")]
    [Consumes("application/x-www-form-urlencoded")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [EnableRateLimiting("unsubscribe")]
    public async Task<IActionResult> Unsubscribe(int subscriberId, string signature, CancellationToken ct)
    {
        if (!emailDelivery.IsConfigured || !emailDelivery.VerifyUnsubscribeSignature(subscriberId, signature))
        {
            return NotFound();
        }

        if (!Request.HasFormContentType)
        {
            return BadRequest();
        }

        var form = await Request.ReadFormAsync(ct);
        if (!string.Equals(form["List-Unsubscribe"], "One-Click", StringComparison.Ordinal))
        {
            return BadRequest();
        }

        var subscriber = await db.NewsletterSubscribers
            .FirstOrDefaultAsync(x => x.Id == subscriberId, ct);
        if (subscriber is null)
        {
            return NotFound();
        }

        if (subscriber.IsActive)
        {
            subscriber.IsActive = false;
            await db.SaveChangesAsync(ct);
        }

        return StatusCode(StatusCodes.Status202Accepted);
    }

    private async Task NotifyLeadAsync(
        string idempotencyKey,
        string leadType,
        string subject,
        string name,
        string email,
        string phone,
        string details,
        CancellationToken ct)
    {
        try
        {
            await emailDelivery.SendLeadNotificationAsync(idempotencyKey, leadType, subject, name, email, phone, details, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError("Resend notification failed for {LeadType} ({LeadIdempotencyKey}, {ErrorType}).",
                leadType, idempotencyKey, ex.GetType().Name);
        }
    }
}
