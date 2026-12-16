using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using PortfolioApi.Data;
using PortfolioApi.Security;
using PortfolioApi.Services;

namespace PortfolioApi.Controllers;

[ApiController]
[Route("api/admin/content")]
[AdminApiKey]
[EnableRateLimiting("admin")]
public sealed class SiteContentAdminController(PortfolioDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SiteContentSummary>>> List(CancellationToken ct)
    {
        var items = await db.SiteContentDocuments.AsNoTracking()
            .OrderBy(x => x.Key)
            .Select(x => new SiteContentSummary(x.Key, x.ContentType, x.UpdatedAtUtc, x.Content.Length))
            .ToListAsync(ct);
        return Ok(items);
    }

    [HttpGet("{key}")]
    public async Task<ActionResult<SiteContentResponse>> Get(string key, CancellationToken ct)
    {
        if (!SiteContentCatalog.TryGetContentType(key, out _)) return NotFound();
        var item = await db.SiteContentDocuments.AsNoTracking().FirstOrDefaultAsync(x => x.Key == key, ct);
        return item is null
            ? NotFound()
            : Ok(new SiteContentResponse(item.Key, item.ContentType, item.Content, item.UpdatedAtUtc));
    }

    [HttpPut("{key}")]
    [RequestSizeLimit(1_100_000)]
    public async Task<ActionResult<SiteContentResponse>> Update(
        string key,
        [FromBody] SiteContentUpdateRequest request,
        CancellationToken ct)
    {
        if (!SiteContentCatalog.TryGetContentType(key, out var contentType)) return NotFound();
        if (string.IsNullOrWhiteSpace(request.Content)) return BadRequest(new { error = "Content cannot be empty." });
        if (request.Content.Length > 250_000) return BadRequest(new { error = "Content exceeds the 250,000 character limit." });

        if (contentType == "application/json")
        {
            try
            {
                if (!SiteContentCatalog.IsValidJsonDocument(key, request.Content))
                {
                    return BadRequest(new { error = "The JSON has the wrong document shape or invalid pricing values." });
                }
            }
            catch (JsonException) { return BadRequest(new { error = "Content must be valid JSON." }); }
        }

        var item = await db.SiteContentDocuments.FirstOrDefaultAsync(x => x.Key == key, ct);
        if (item is null) return NotFound();

        item.Content = request.Content;
        item.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return Ok(new SiteContentResponse(item.Key, item.ContentType, item.Content, item.UpdatedAtUtc));
    }
}

public sealed record SiteContentSummary(string Key, string ContentType, DateTime UpdatedAtUtc, int CharacterCount);

public sealed record SiteContentResponse(string Key, string ContentType, string Content, DateTime UpdatedAtUtc);

public sealed class SiteContentUpdateRequest
{
    public string Content { get; set; } = "";
}
