using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using PortfolioApi.Data;
using PortfolioApi.DTOs;
using PortfolioApi.Models;

namespace PortfolioApi.Controllers;

[ApiController]
[Route("api/leads")]
[EnableRateLimiting("leads")]
public class LeadsController(PortfolioDbContext db) : ControllerBase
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

        return StatusCode(StatusCodes.Status201Created, new
        {
            id = entity.Id,
            plan = entity.Plan,
            status = entity.Status,
            createdAtUtc = entity.CreatedAtUtc,
            message = "Maintenance inquiry logged."
        });
    }
}
