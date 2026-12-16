using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using PortfolioApi.Data;
using PortfolioApi.Models;

namespace PortfolioApi.Services;

public static class SiteContentSeeder
{
    public static async Task SeedMissingAsync(
        PortfolioDbContext db,
        ILogger logger,
        CancellationToken cancellationToken = default)
    {
        var existingKeys = await db.SiteContentDocuments
            .Select(x => x.Key)
            .ToHashSetAsync(cancellationToken);

        var added = 0;
        foreach (var (key, relativePath) in SiteContentCatalog.SeedFiles)
        {
            if (existingKeys.Contains(key))
            {
                continue;
            }

            var path = Path.Combine(AppContext.BaseDirectory, "ContentSeed", relativePath.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(path))
            {
                logger.LogWarning("Seed file missing for key {Key}: {RelativePath}", key, relativePath);
                continue;
            }

            var content = await File.ReadAllTextAsync(path, cancellationToken);
            SiteContentCatalog.TryGetContentType(key, out var contentType);
            db.SiteContentDocuments.Add(new SiteContentDocument
            {
                Key = key,
                ContentType = contentType,
                Content = content,
                UpdatedAtUtc = DateTime.UtcNow
            });
            added++;
        }

        if (added > 0)
        {
            await db.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Seeded {Count} missing site content documents from bundled live content files.", added);
        }
    }
}

public static partial class SiteContentCatalog
{
    private static readonly HashSet<string> ArrayDocuments = new(StringComparer.OrdinalIgnoreCase)
    {
        "projects",
        "courses",
        "experience",
        "skills",
        "services",
        "faqs",
        "process",
        "testimonials",
        "certificates",
        "articles-index"
    };

    [GeneratedRegex("^article-[a-z0-9][a-z0-9-]{0,100}$", RegexOptions.Compiled)]
    private static partial Regex DynamicArticleKeyPattern();

    public static IReadOnlyDictionary<string, string> SeedFiles { get; } =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["profile"] = "data/profile.json",
            ["projects"] = "data/projects.json",
            ["courses"] = "data/courses.json",
            ["experience"] = "data/experience.json",
            ["skills"] = "data/skills.json",
            ["services"] = "data/services.json",
            ["faqs"] = "data/faqs.json",
            ["process"] = "data/process.json",
            ["testimonials"] = "data/testimonials.json",
            ["certificates"] = "data/certificates.json",
            ["articles-index"] = "content/articles/index.json",
            ["article-deverp-wal"] = "content/articles/deverp-wal.md",
            ["article-efcore-tuning"] = "content/articles/efcore-tuning.md",
            ["article-clean-architecture"] = "content/articles/clean-architecture.md",
            ["devcare-pricing"] = "data/devcare-pricing.json"
        };

    public static bool IsDynamicArticleKey(string? key) =>
        !string.IsNullOrWhiteSpace(key) && DynamicArticleKeyPattern().IsMatch(key.Trim());

    public static string NormalizeKey(string key) => key.Trim().ToLowerInvariant();

    public static bool TryGetContentType(string key, out string contentType)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            contentType = "";
            return false;
        }

        var normalized = NormalizeKey(key);
        if (SeedFiles.TryGetValue(normalized, out var path))
        {
            contentType = path.EndsWith(".md", StringComparison.OrdinalIgnoreCase)
                ? "text/markdown"
                : "application/json";
            return true;
        }

        if (IsDynamicArticleKey(normalized))
        {
            contentType = "text/markdown";
            return true;
        }

        contentType = "";
        return false;
    }

    public static bool IsValidJsonDocument(string key, string content)
    {
        using var parsed = JsonDocument.Parse(content);
        var normalized = NormalizeKey(key);
        var expected = ArrayDocuments.Contains(normalized)
            ? JsonValueKind.Array
            : JsonValueKind.Object;
        if (parsed.RootElement.ValueKind != expected) return false;
        if (expected == JsonValueKind.Array
            && parsed.RootElement.EnumerateArray().Any(item => item.ValueKind != JsonValueKind.Object))
        {
            return false;
        }

        if (!normalized.Equals("devcare-pricing", StringComparison.OrdinalIgnoreCase)) return true;

        var root = parsed.RootElement;
        var hasTopLevel = HasPositiveNumber(root, "devCareQuarterly")
            && HasPositiveNumber(root, "devCareAnnual")
            && HasPositiveNumber(root, "devCarePlusQuarterly")
            && HasPositiveNumber(root, "devCarePlusAnnual");
        if (!hasTopLevel) return false;

        if (root.TryGetProperty("packages", out var packages))
        {
            if (packages.ValueKind != JsonValueKind.Array) return false;
            foreach (var pkg in packages.EnumerateArray())
            {
                if (pkg.ValueKind != JsonValueKind.Object) return false;
                if (!pkg.TryGetProperty("name", out var nameProp)
                    || nameProp.ValueKind != JsonValueKind.String
                    || string.IsNullOrWhiteSpace(nameProp.GetString()))
                {
                    return false;
                }
                if (!pkg.TryGetProperty("price", out var priceProp)
                    || priceProp.ValueKind != JsonValueKind.Number
                    || !priceProp.TryGetDecimal(out var priceVal)
                    || priceVal < 0)
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static bool HasPositiveNumber(JsonElement root, string propertyName) =>
        root.TryGetProperty(propertyName, out var value)
        && value.ValueKind == JsonValueKind.Number
        && value.TryGetDecimal(out var amount)
        && amount > 0;
}
