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

        foreach (var (key, relativePath) in SiteContentCatalog.SeedFiles)
        {
            if (existingKeys.Contains(key))
            {
                continue;
            }

            var path = Path.Combine(AppContext.BaseDirectory, "ContentSeed", relativePath.Replace('/', Path.DirectorySeparatorChar));
            var content = await File.ReadAllTextAsync(path, cancellationToken);
            SiteContentCatalog.TryGetContentType(key, out var contentType);
            db.SiteContentDocuments.Add(new SiteContentDocument
            {
                Key = key,
                ContentType = contentType,
                Content = content,
                UpdatedAtUtc = DateTime.UtcNow
            });
        }

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Seeded missing site content documents from the bundled live content files.");
    }
}

public static class SiteContentCatalog
{
    private static readonly HashSet<string> ArrayDocuments = new(StringComparer.OrdinalIgnoreCase)
    {
        "projects", "experience", "skills", "services", "faqs", "process", "testimonials", "certificates", "articles-index"
    };

    public static IReadOnlyDictionary<string, string> SeedFiles { get; } =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["profile"] = "data/profile.json",
            ["projects"] = "data/projects.json",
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

    public static bool TryGetContentType(string key, out string contentType)
    {
        if (SeedFiles.TryGetValue(key, out var path))
        {
            contentType = path.EndsWith(".md", StringComparison.OrdinalIgnoreCase)
                ? "text/markdown"
                : "application/json";
            return true;
        }

        contentType = "";
        return false;
    }

    public static bool IsValidJsonDocument(string key, string content)
    {
        using var parsed = System.Text.Json.JsonDocument.Parse(content);
        var expected = ArrayDocuments.Contains(key)
            ? System.Text.Json.JsonValueKind.Array
            : System.Text.Json.JsonValueKind.Object;
        if (parsed.RootElement.ValueKind != expected) return false;
        if (expected == System.Text.Json.JsonValueKind.Array
            && parsed.RootElement.EnumerateArray().Any(item => item.ValueKind != System.Text.Json.JsonValueKind.Object))
        {
            return false;
        }

        if (!key.Equals("devcare-pricing", StringComparison.OrdinalIgnoreCase)) return true;
        var root = parsed.RootElement;
        return HasPositiveNumber(root, "devCareQuarterly")
            && HasPositiveNumber(root, "devCareAnnual")
            && HasPositiveNumber(root, "devCarePlusQuarterly")
            && HasPositiveNumber(root, "devCarePlusAnnual");
    }

    private static bool HasPositiveNumber(System.Text.Json.JsonElement root, string propertyName) =>
        root.TryGetProperty(propertyName, out var value)
        && value.ValueKind == System.Text.Json.JsonValueKind.Number
        && value.TryGetDecimal(out var amount)
        && amount > 0;
}
