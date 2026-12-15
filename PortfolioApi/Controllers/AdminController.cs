using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using PortfolioApi.Data;
using PortfolioApi.DTOs;
using PortfolioApi.Models;
using PortfolioApi.Security;

namespace PortfolioApi.Controllers;

[ApiController]
[Route("api/admin")]
[AdminApiKey]
[EnableRateLimiting("admin")]
public class AdminController(PortfolioDbContext db) : ControllerBase
{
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
