using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using PortfolioApi.Data;
using PortfolioApi.Models;
using PortfolioApi.Security;
using PortfolioApi.Services;

namespace PortfolioApi.Controllers;

[ApiController]
[Route("api/admin/content")]
[AdminApiKey]
[EnableRateLimiting("admin")]
public sealed class SiteContentAdminController(PortfolioDbContext db) : ControllerBase
{
    private const int CurrentBackupSchemaVersion = 1;
    private const int MaxDocumentCharacters = 250_000;
    private static readonly JsonSerializerOptions IndentedJson = new() { WriteIndented = true };

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SiteContentSummary>>> List(CancellationToken ct)
    {
        var items = await db.SiteContentDocuments.AsNoTracking()
            .OrderBy(x => x.Key)
            .Select(x => new SiteContentSummary(x.Key, x.ContentType, x.UpdatedAtUtc, x.Content.Length))
            .ToListAsync(ct);
        return Ok(items);
    }

    [HttpGet("export")]
    public async Task<IActionResult> Export(CancellationToken ct)
    {
        var docs = await db.SiteContentDocuments.AsNoTracking()
            .OrderBy(x => x.Key)
            .ToListAsync(ct);

        var documentMap = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
        foreach (var doc in docs)
        {
            if (!SiteContentCatalog.TryGetContentType(doc.Key, out var contentType))
            {
                continue;
            }

            if (contentType == "application/json")
            {
                try
                {
                    using var parsed = JsonDocument.Parse(doc.Content);
                    documentMap[doc.Key] = parsed.RootElement.Clone();
                }
                catch (JsonException)
                {
                    documentMap[doc.Key] = doc.Content;
                }
            }
            else
            {
                documentMap[doc.Key] = doc.Content;
            }
        }

        Response.Headers.CacheControl = "no-store, max-age=0";
        return Ok(new
        {
            schemaVersion = CurrentBackupSchemaVersion,
            exportedAtUtc = DateTime.UtcNow,
            uploadsNote = "Image files stored under /uploads/ on the API host are not embedded in this JSON backup. Back up PortfolioApi/wwwroot/uploads/ separately when migrating hosts.",
            documents = documentMap
        });
    }

    [HttpPost("import")]
    [RequestSizeLimit(5_500_000)]
    public async Task<IActionResult> Import([FromBody] SiteContentImportRequest request, CancellationToken ct)
    {
        if (request is null)
        {
            return BadRequest(new { error = "Import payload is required." });
        }

        var mode = (request.Mode ?? "").Trim().ToLowerInvariant();
        if (mode is not ("merge" or "replace"))
        {
            return BadRequest(new { error = "Mode must be 'merge' or 'replace'." });
        }

        if (request.Backup.ValueKind != JsonValueKind.Object)
        {
            return BadRequest(new { error = "Backup must be a valid JSON object." });
        }

        if (!request.Backup.TryGetProperty("schemaVersion", out var versionProp)
            || versionProp.ValueKind != JsonValueKind.Number
            || !versionProp.TryGetInt32(out var schemaVersion)
            || schemaVersion != CurrentBackupSchemaVersion)
        {
            return BadRequest(new { error = $"Unsupported or missing schemaVersion. Expected {CurrentBackupSchemaVersion}." });
        }

        if (!request.Backup.TryGetProperty("documents", out var docsProp)
            || docsProp.ValueKind != JsonValueKind.Object)
        {
            return BadRequest(new { error = "Backup must include a 'documents' JSON object." });
        }

        var validatedDocs = new Dictionary<string, (string ContentType, string Content)>(StringComparer.OrdinalIgnoreCase);

        foreach (var prop in docsProp.EnumerateObject())
        {
            var normalizedKey = SiteContentCatalog.NormalizeKey(prop.Name);
            if (!SiteContentCatalog.TryGetContentType(normalizedKey, out var contentType))
            {
                return BadRequest(new { error = $"Invalid or unsupported document key '{prop.Name}'." });
            }

            string serializedContent;
            if (contentType == "application/json")
            {
                if (prop.Value.ValueKind == JsonValueKind.String)
                {
                    serializedContent = prop.Value.GetString() ?? "";
                }
                else if (prop.Value.ValueKind is JsonValueKind.Object or JsonValueKind.Array)
                {
                    serializedContent = JsonSerializer.Serialize(prop.Value, IndentedJson);
                }
                else
                {
                    return BadRequest(new { error = $"Document '{normalizedKey}' must be a JSON object, array, or JSON string." });
                }

                if (string.IsNullOrWhiteSpace(serializedContent) || serializedContent.Length > MaxDocumentCharacters)
                {
                    return BadRequest(new { error = $"Document '{normalizedKey}' is empty or exceeds the {MaxDocumentCharacters:N0} character limit." });
                }

                try
                {
                    if (!SiteContentCatalog.IsValidJsonDocument(normalizedKey, serializedContent))
                    {
                        return BadRequest(new { error = $"Document '{normalizedKey}' has an invalid JSON structure or pricing values." });
                    }
                }
                catch (JsonException)
                {
                    return BadRequest(new { error = $"Document '{normalizedKey}' contains invalid JSON." });
                }
            }
            else
            {
                if (prop.Value.ValueKind != JsonValueKind.String)
                {
                    return BadRequest(new { error = $"Markdown document '{normalizedKey}' must be a string." });
                }

                try
                {
                    serializedContent = prop.Value.GetString() ?? "";
                }
                catch (InvalidOperationException)
                {
                    return BadRequest(new { error = $"Markdown document '{normalizedKey}' contains invalid UTF-8 text." });
                }

                if (string.IsNullOrWhiteSpace(serializedContent) || serializedContent.Length > MaxDocumentCharacters)
                {
                    return BadRequest(new { error = $"Markdown document '{normalizedKey}' is empty or exceeds the {MaxDocumentCharacters:N0} character limit." });
                }
            }

            validatedDocs[normalizedKey] = (contentType, serializedContent);
        }

        if (validatedDocs.Count == 0)
        {
            return BadRequest(new { error = "Backup contains no valid documents to import." });
        }

        var counts = BuildPreviewCounts(validatedDocs);

        if (request.DryRun)
        {
            return Ok(new
            {
                dryRun = true,
                applied = false,
                mode,
                schemaVersion,
                counts,
                keys = validatedDocs.Keys.OrderBy(k => k, StringComparer.OrdinalIgnoreCase).ToArray()
            });
        }

        var now = DateTime.UtcNow;
        var strategy = db.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await db.Database.BeginTransactionAsync(ct);

            var existing = await db.SiteContentDocuments.ToListAsync(ct);
            var existingByKey = existing.ToDictionary(x => x.Key, StringComparer.OrdinalIgnoreCase);

            if (mode == "replace")
            {
                foreach (var doc in existing)
                {
                    if (!validatedDocs.ContainsKey(doc.Key))
                    {
                        db.SiteContentDocuments.Remove(doc);
                    }
                }
            }

            foreach (var (key, (contentType, content)) in validatedDocs)
            {
                if (existingByKey.TryGetValue(key, out var entity))
                {
                    entity.ContentType = contentType;
                    entity.Content = content;
                    entity.UpdatedAtUtc = now;
                }
                else
                {
                    db.SiteContentDocuments.Add(new SiteContentDocument
                    {
                        Key = key,
                        ContentType = contentType,
                        Content = content,
                        UpdatedAtUtc = now
                    });
                }
            }

            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        });

        return Ok(new
        {
            dryRun = false,
            applied = true,
            mode,
            schemaVersion,
            counts,
            updatedAtUtc = now
        });
    }

    [HttpGet("{key}")]
    public async Task<ActionResult<SiteContentResponse>> Get(string key, CancellationToken ct)
    {
        var normalized = SiteContentCatalog.NormalizeKey(key);
        if (!SiteContentCatalog.TryGetContentType(normalized, out _)) return NotFound();
        var item = await db.SiteContentDocuments.AsNoTracking().FirstOrDefaultAsync(x => x.Key == normalized, ct);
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
        var normalized = SiteContentCatalog.NormalizeKey(key);
        if (!SiteContentCatalog.TryGetContentType(normalized, out var contentType)) return NotFound();
        if (string.IsNullOrWhiteSpace(request.Content)) return BadRequest(new { error = "Content cannot be empty." });
        if (request.Content.Length > MaxDocumentCharacters) return BadRequest(new { error = $"Content exceeds the {MaxDocumentCharacters:N0} character limit." });

        if (contentType == "application/json")
        {
            try
            {
                if (!SiteContentCatalog.IsValidJsonDocument(normalized, request.Content))
                {
                    return BadRequest(new { error = "The JSON has the wrong document shape or invalid pricing values." });
                }
            }
            catch (JsonException) { return BadRequest(new { error = "Content must be valid JSON." }); }
        }

        var now = DateTime.UtcNow;
        var item = await db.SiteContentDocuments.FirstOrDefaultAsync(x => x.Key == normalized, ct);
        if (item is null)
        {
            item = new SiteContentDocument
            {
                Key = normalized,
                ContentType = contentType,
                Content = request.Content,
                UpdatedAtUtc = now
            };
            db.SiteContentDocuments.Add(item);
        }
        else
        {
            item.ContentType = contentType;
            item.Content = request.Content;
            item.UpdatedAtUtc = now;
        }

        await db.SaveChangesAsync(ct);
        return Ok(new SiteContentResponse(item.Key, item.ContentType, item.Content, item.UpdatedAtUtc));
    }

    [HttpDelete("{key}")]
    public async Task<IActionResult> Delete(string key, CancellationToken ct)
    {
        var normalized = SiteContentCatalog.NormalizeKey(key);
        if (!SiteContentCatalog.IsDynamicArticleKey(normalized))
        {
            return BadRequest(new { error = "Only dynamic article documents (article-{slug}) can be deleted." });
        }

        var item = await db.SiteContentDocuments.FirstOrDefaultAsync(x => x.Key == normalized, ct);
        if (item is null) return NotFound();

        db.SiteContentDocuments.Remove(item);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    private static ImportPreviewCounts BuildPreviewCounts(
        Dictionary<string, (string ContentType, string Content)> docs)
    {
        static int CountJsonArray(Dictionary<string, (string ContentType, string Content)> map, string key)
        {
            if (!map.TryGetValue(key, out var entry)) return 0;
            using var parsed = JsonDocument.Parse(entry.Content);
            return parsed.RootElement.ValueKind == JsonValueKind.Array
                ? parsed.RootElement.GetArrayLength()
                : 0;
        }

        var devCarePackages = 0;
        if (docs.TryGetValue("devcare-pricing", out var pricingEntry))
        {
            using var parsed = JsonDocument.Parse(pricingEntry.Content);
            if (parsed.RootElement.TryGetProperty("packages", out var pkgs) && pkgs.ValueKind == JsonValueKind.Array)
            {
                devCarePackages = pkgs.GetArrayLength();
            }
            else
            {
                devCarePackages = 4;
            }
        }

        var articleDocs = docs.Keys.Count(SiteContentCatalog.IsDynamicArticleKey);
        var articlesFromIndex = CountJsonArray(docs, "articles-index");

        return new ImportPreviewCounts(
            Projects: CountJsonArray(docs, "projects"),
            Articles: Math.Max(articleDocs, articlesFromIndex),
            Courses: CountJsonArray(docs, "courses"),
            Services: CountJsonArray(docs, "services"),
            DevcarePackages: devCarePackages,
            Testimonials: CountJsonArray(docs, "testimonials"),
            Skills: CountJsonArray(docs, "skills"),
            TotalDocuments: docs.Count);
    }
}

public sealed record SiteContentSummary(string Key, string ContentType, DateTime UpdatedAtUtc, int CharacterCount);

public sealed record SiteContentResponse(string Key, string ContentType, string Content, DateTime UpdatedAtUtc);

public sealed class SiteContentUpdateRequest
{
    public string Content { get; set; } = "";
}

public sealed class SiteContentImportRequest
{
    public string Mode { get; set; } = "merge";
    public bool DryRun { get; set; } = true;
    public JsonElement Backup { get; set; }
}

public sealed record ImportPreviewCounts(
    int Projects,
    int Articles,
    int Courses,
    int Services,
    int DevcarePackages,
    int Testimonials,
    int Skills,
    int TotalDocuments);
