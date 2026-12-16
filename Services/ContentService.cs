using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using PortfolioApp.Models;

namespace PortfolioApp.Services;

public sealed class ContentService(HttpClient http, NavigationManager navigation, IJSRuntime js)
{
    private const string DefaultApiBaseUrl = "https://ibrahimtarek-api.runasp.net";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web) { WriteIndented = true };
    private static readonly TimeSpan ApiTimeout = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan RetryApiAfter = TimeSpan.FromSeconds(30);
    private static readonly Regex ArticleSlugRegex = new("^[a-z0-9][a-z0-9-]{0,100}$", RegexOptions.Compiled);

    private Profile? _bundledProfile;
    private string? _apiBaseUrl;
    private DateTimeOffset _apiUnavailableUntil;
    private Dictionary<string, JsonElement>? _cmsBackupDocuments;
    private bool _cmsBackupAttempted;

    public Task<List<Project>> GetProjectsAsync() => ReadAsync<List<Project>>("projects", "data/projects.json");
    public Task<List<Experience>> GetExperienceAsync() => ReadAsync<List<Experience>>("experience", "data/experience.json");
    public Task<List<Skill>> GetSkillsAsync() => ReadAsync<List<Skill>>("skills", "data/skills.json");

    public async Task<Profile> GetProfileAsync()
    {
        var profile = await ReadAsync<Profile>("profile", "data/profile.json");
        if (!string.IsNullOrWhiteSpace(profile.ApiBaseUrl))
            _apiBaseUrl = profile.ApiBaseUrl.TrimEnd('/');
        return profile;
    }

    public Task<List<ServiceItem>> GetServicesAsync() => ReadAsync<List<ServiceItem>>("services", "data/services.json");
    public Task<List<FaqItem>> GetFaqsAsync() => ReadAsync<List<FaqItem>>("faqs", "data/faqs.json");
    public Task<List<ProcessStep>> GetProcessStepsAsync() => ReadAsync<List<ProcessStep>>("process", "data/process.json");
    public Task<List<Testimonial>> GetTestimonialsAsync() => ReadAsync<List<Testimonial>>("testimonials", "data/testimonials.json");
    public Task<List<Certificate>> GetCertificatesAsync() => ReadAsync<List<Certificate>>("certificates", "data/certificates.json");
    public Task<DevCarePricing> GetDevCarePricingAsync() => ReadAsync<DevCarePricing>("devcare-pricing", "data/devcare-pricing.json");
    public Task<List<ArticleItem>> GetArticleIndexAsync() => ReadAsync<List<ArticleItem>>("articles-index", "content/articles/index.json");

    public async Task<List<CourseTrack>> GetCoursesAsync()
    {
        var courses = await ReadAsync<List<CourseTrack>>("courses", "data/courses.json");
        return courses.Count > 0 ? courses : GetDefaultCourses();
    }

    public async Task<string> GetArticleMarkdownAsync(string fallbackPath)
    {
        var key = DeriveArticleDocumentKey(fallbackPath);
        return string.IsNullOrEmpty(key)
            ? await ReadBundledTextAsync(fallbackPath)
            : await ReadTextDocumentAsync(key, fallbackPath);
    }

    public Task<string> GetArticleMarkdownBySlugAsync(string slug, string? fallbackPath = null)
    {
        var normalized = NormalizeArticleSlug(slug);
        var path = string.IsNullOrWhiteSpace(fallbackPath) ? $"content/articles/{normalized}.md" : fallbackPath;
        if (string.IsNullOrEmpty(normalized))
            return ReadBundledTextAsync(path);

        return ReadTextDocumentAsync($"article-{normalized}", path);
    }

    public string ResolveMediaUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return "";

        var trimmed = url.Trim();
        if (trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
            trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            trimmed.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
        {
            return trimmed;
        }

        if (trimmed.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase) ||
            trimmed.StartsWith("uploads/", StringComparison.OrdinalIgnoreCase))
        {
            var apiBase = string.IsNullOrWhiteSpace(_apiBaseUrl)
                ? DefaultApiBaseUrl
                : _apiBaseUrl.TrimEnd('/');
            return $"{apiBase}/{trimmed.TrimStart('/')}";
        }

        return trimmed.TrimStart('/');
    }

    public async Task TrackPageViewAsync(string? route)
    {
        try
        {
            if (DateTimeOffset.UtcNow < _apiUnavailableUntil)
                return;

            var dntEnabled = false;
            try
            {
                dntEnabled = await js.InvokeAsync<bool>("portfolioIsDntEnabled");
            }
            catch
            {
                // Ignore JS interop failures
            }

            if (dntEnabled)
                return;

            var normalizedRoute = NormalizeAnalyticsRoute(route);
            var apiBase = await GetApiBaseUrlAsync();
            using var timeout = new CancellationTokenSource(ApiTimeout);
            var endpoint = new Uri(new Uri(apiBase), "api/analytics/pageview");
            using var response = await http.PostAsJsonAsync(endpoint, new { route = normalizedRoute }, timeout.Token);
        }
        catch
        {
            // First-party analytics must never block or surface errors to visitors.
        }
    }

    public Task<string> GetRawAsync(string path) => ReadBundledTextAsync(path);
    public string Serialize<T>(T value) => JsonSerializer.Serialize(value, JsonOptions);

    public static Dictionary<string, JsonElement>? TryParseCmsBackupDocuments(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return null;

        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
                return null;

            if (!doc.RootElement.TryGetProperty("schemaVersion", out var versionEl) ||
                versionEl.ValueKind != JsonValueKind.Number ||
                !versionEl.TryGetInt32(out var version) ||
                version != 1)
            {
                return null;
            }

            if (!doc.RootElement.TryGetProperty("documents", out var docsEl) ||
                docsEl.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            var result = new Dictionary<string, JsonElement>(StringComparer.OrdinalIgnoreCase);
            foreach (var prop in docsEl.EnumerateObject())
            {
                result[prop.Name] = prop.Value.Clone();
            }

            return result;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private async Task<T> ReadAsync<T>(string key, string fallbackPath)
    {
        try
        {
            var content = await ReadApiDocumentAsync(key);
            var value = JsonSerializer.Deserialize<T>(content, JsonOptions);
            if (value is not null) return value;
        }
        catch (Exception ex) when (IsContentSourceFailure(ex))
        {
            _apiUnavailableUntil = DateTimeOffset.UtcNow.Add(RetryApiAfter);
        }

        var (ok, bundled) = await TryReadBundledJsonAsync<T>(fallbackPath);
        if (ok && bundled is not null)
            return bundled;

        var backupValue = await TryReadFromCmsBackupAsync<T>(key);
        if (backupValue is not null)
            return backupValue;

        return Activator.CreateInstance<T>()!;
    }

    private async Task<string> ReadTextDocumentAsync(string key, string fallbackPath)
    {
        try
        {
            var apiContent = await ReadApiDocumentAsync(key);
            if (!string.IsNullOrWhiteSpace(apiContent))
                return apiContent;
        }
        catch (Exception ex) when (IsContentSourceFailure(ex))
        {
            _apiUnavailableUntil = DateTimeOffset.UtcNow.Add(RetryApiAfter);
        }

        var bundled = await ReadBundledTextAsync(fallbackPath);
        if (!string.IsNullOrWhiteSpace(bundled))
            return bundled;

        return await TryReadTextFromCmsBackupAsync(key);
    }

    private async Task<string> ReadApiDocumentAsync(string key)
    {
        if (DateTimeOffset.UtcNow < _apiUnavailableUntil)
            throw new HttpRequestException("Content API is temporarily unavailable.");

        var apiBase = await GetApiBaseUrlAsync();
        using var timeout = new CancellationTokenSource(ApiTimeout);
        var url = new Uri(new Uri(apiBase), $"api/content/{Uri.EscapeDataString(key)}");
        var content = await http.GetStringAsync(url, timeout.Token);
        _apiUnavailableUntil = DateTimeOffset.MinValue;
        return content;
    }

    private async Task<string> GetApiBaseUrlAsync()
    {
        if (!string.IsNullOrWhiteSpace(_apiBaseUrl)) return EnsureTrailingSlash(_apiBaseUrl);

        if (_bundledProfile is null)
        {
            var (_, parsed) = await TryReadBundledJsonAsync<Profile>("data/profile.json");
            _bundledProfile = parsed ?? new Profile();
        }

        _apiBaseUrl = string.IsNullOrWhiteSpace(_bundledProfile.ApiBaseUrl)
            ? DefaultApiBaseUrl
            : _bundledProfile.ApiBaseUrl.TrimEnd('/');
        return EnsureTrailingSlash(_apiBaseUrl);
    }

    private async Task<(bool Ok, T? Value)> TryReadBundledJsonAsync<T>(string path)
    {
        try
        {
            var url = new Uri(new Uri(navigation.BaseUri), AddFallbackVersion(path)).ToString();
            var value = await http.GetFromJsonAsync<T>(url, JsonOptions);
            return (value is not null, value);
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or TaskCanceledException)
        {
            return (false, default);
        }
    }

    private async Task<string> ReadBundledTextAsync(string path)
    {
        try
        {
            var url = new Uri(new Uri(navigation.BaseUri), AddFallbackVersion(path)).ToString();
            return await http.GetStringAsync(url);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return "";
        }
    }

    private async Task<T?> TryReadFromCmsBackupAsync<T>(string key)
    {
        var docs = await GetCmsBackupDocumentsAsync();
        if (docs is null || !docs.TryGetValue(key, out var element))
            return default;

        try
        {
            if (element.ValueKind == JsonValueKind.String)
            {
                var raw = element.GetString();
                if (!string.IsNullOrWhiteSpace(raw))
                    return JsonSerializer.Deserialize<T>(raw, JsonOptions);
                return default;
            }

            return element.Deserialize<T>(JsonOptions);
        }
        catch (JsonException)
        {
            return default;
        }
    }

    private async Task<string> TryReadTextFromCmsBackupAsync(string key)
    {
        var docs = await GetCmsBackupDocumentsAsync();
        if (docs is null || !docs.TryGetValue(key, out var element))
            return "";

        return element.ValueKind == JsonValueKind.String
            ? element.GetString() ?? ""
            : element.GetRawText();
    }

    private async Task<Dictionary<string, JsonElement>?> GetCmsBackupDocumentsAsync()
    {
        if (_cmsBackupAttempted)
            return _cmsBackupDocuments;

        _cmsBackupAttempted = true;
        var json = await ReadBundledTextAsync("data/cms-backup.json");
        _cmsBackupDocuments = TryParseCmsBackupDocuments(json);
        return _cmsBackupDocuments;
    }

    private static string DeriveArticleDocumentKey(string fallbackPath)
    {
        if (string.IsNullOrWhiteSpace(fallbackPath))
            return "";

        var fileName = fallbackPath.Split('/').Last().Split('?')[0].Trim();
        if (fileName.EndsWith(".md", StringComparison.OrdinalIgnoreCase))
            fileName = fileName[..^3];

        var slug = NormalizeArticleSlug(fileName);
        return string.IsNullOrEmpty(slug) ? "" : $"article-{slug}";
    }

    private static string NormalizeArticleSlug(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return "";

        var slug = raw.Trim().ToLowerInvariant();
        return ArticleSlugRegex.IsMatch(slug) ? slug : "";
    }

    private static string NormalizeAnalyticsRoute(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return "/";

        var cleaned = raw.Trim();
        var qIdx = cleaned.IndexOfAny(['?', '#']);
        if (qIdx >= 0)
            cleaned = cleaned[..qIdx];

        if (!cleaned.StartsWith('/'))
            cleaned = "/" + cleaned;

        if (cleaned.Length > 1)
            cleaned = cleaned.TrimEnd('/');

        cleaned = cleaned.ToLowerInvariant();
        return cleaned.Length > 200 ? cleaned[..200] : cleaned;
    }

    private static List<CourseTrack> GetDefaultCourses() =>
    [
        new()
        {
            Id = "csharp-dotnet-foundations",
            Title = "C# & .NET Foundations",
            TitleAr = "أساسيات C# و .NET",
            Summary = "Modern C#, OOP, LINQ, async/await, dependency injection, and writing clean maintainable code.",
            SummaryAr = "لغة C# الحديثة، البرمجة كائنية التوجه، LINQ، البرمجة غير المتزامنة، وكتابة كود نظيف قابل للصيانة.",
            Tags = ["C#", ".NET", "LINQ", "Async/Await"],
            Published = true,
            SortOrder = 1
        },
        new()
        {
            Id = "aspnet-core-apis-efcore",
            Title = "ASP.NET Core APIs & EF Core",
            TitleAr = "واجهات ASP.NET Core و EF Core",
            Summary = "Production RESTful APIs, Clean Architecture, EF Core query tuning, SQL Server modeling, and JWT/Identity auth.",
            SummaryAr = "بناء واجهات RESTful APIs، المعمارية النظيفة، تحسين استعلامات EF Core، تصميم SQL Server، والمصادقة بـ JWT وIdentity.",
            Tags = ["ASP.NET Core", "EF Core", "SQL Server", "Clean Architecture"],
            Published = true,
            SortOrder = 2
        },
        new()
        {
            Id = "ai-assisted-development",
            Title = "AI-Assisted Development",
            TitleAr = "التطوير بمساعدة الذكاء الاصطناعي",
            Summary = "Using AI coding assistants responsibly to accelerate backend workflows, reviews, and tests while keeping architectural ownership.",
            SummaryAr = "توظيف أدوات الذكاء الاصطناعي بمسؤولية لتسريع التطوير والمراجعة والاختبارات مع الحفاظ الكامل على جودة المعمارية.",
            Tags = ["AI Workflows", "Code Review", "Testing", "Productivity"],
            Published = true,
            SortOrder = 3
        },
        new()
        {
            Id = "data-structures-algorithms",
            Title = "Data Structures & Algorithms",
            TitleAr = "هياكل البيانات والخوارزميات",
            Summary = "Core data structures, time/space complexity, and practical problem-solving patterns for technical interviews.",
            SummaryAr = "هياكل البيانات الأساسية، تحليل التعقيد الزمني والمكاني، وأنماط حل المشكلات العملية للمقابلات التقنية.",
            Tags = ["DSA", "Problem Solving", "Complexity", "Interviews"],
            Published = true,
            SortOrder = 4
        },
        new()
        {
            Id = "system-design",
            Title = "System Design",
            TitleAr = "تصميم الأنظمة",
            Summary = "Practical backend system design: relational modeling, caching, rate limiting, reliability, and deployment trade-offs.",
            SummaryAr = "تصميم الأنظمة الخلفية عمليًا: نمذجة البيانات، التخزين المؤقت، تحديد المعدل، الموثوقية، ومقايضات النشر.",
            Tags = ["System Design", "Caching", "Scalability", "Architecture"],
            Published = true,
            SortOrder = 5
        }
    ];

    private static bool IsContentSourceFailure(Exception ex) =>
        ex is HttpRequestException or JsonException or TaskCanceledException or UriFormatException;

    private static string AddFallbackVersion(string path) =>
        path.Contains('?') ? path : $"{path}?v=20261216-cms-v2";

    private static string EnsureTrailingSlash(string value) => value.EndsWith('/') ? value : value + "/";
}

public sealed class DevCarePackage
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string NameAr { get; set; } = "";
    public string Tier { get; set; } = "DevCare";
    public string BillingCycle { get; set; } = "Quarterly";
    public decimal Price { get; set; }
    public decimal MonthlyEquivalent { get; set; }
    public string SavingsText { get; set; } = "";
    public string SavingsTextAr { get; set; } = "";
    public string Badge { get; set; } = "";
    public string BadgeAr { get; set; } = "";
    public string ImageUrl { get; set; } = "";
    public string[] Highlights { get; set; } = [];
    public string[] HighlightsAr { get; set; } = [];
    public bool Published { get; set; } = true;
    public int SortOrder { get; set; }
}

public sealed class DevCarePricing
{
    public decimal DevCareQuarterly { get; set; } = 90;
    public decimal DevCareAnnual { get; set; } = 300;
    public decimal DevCarePlusQuarterly { get; set; } = 120;
    public decimal DevCarePlusAnnual { get; set; } = 400;
    public List<DevCarePackage> Packages { get; set; } = [];

    public decimal DevCareQuarterlyMonthly => DevCareQuarterly / 3m;
    public decimal DevCareQuarterlySavings => Math.Max(0, DevCareQuarterly * 4m - DevCareAnnual);
    public decimal DevCareAnnualMonthly => DevCareAnnual / 12m;
    public decimal DevCarePlusQuarterlyMonthly => DevCarePlusQuarterly / 3m;
    public decimal DevCarePlusQuarterlySavings => Math.Max(0, DevCarePlusQuarterly * 4m - DevCarePlusAnnual);
    public decimal DevCarePlusAnnualMonthly => DevCarePlusAnnual / 12m;

    public string Format(decimal amount) => amount.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
    public string Money(decimal amount) => $"${Format(amount)}";

    public string MonthsSaved(decimal quarterly, decimal annual)
    {
        var monthly = quarterly / 3m;
        return monthly <= 0 ? "0" : Format(Math.Max(0, (quarterly * 4m - annual) / monthly));
    }

    public string ArabicMonthsSaved(decimal quarterly, decimal annual)
    {
        var months = MonthsSaved(quarterly, annual);
        return months == "2" ? "شهرين" : $"{months} شهر";
    }

    public List<DevCarePackage> GetPublishedPackages()
    {
        if (Packages is { Count: > 0 })
        {
            return Packages
                .Where(p => p.Published)
                .OrderBy(p => p.SortOrder)
                .ToList();
        }

        return
        [
            new()
            {
                Id = "devcare-quarterly",
                Name = "DevCare Quarterly",
                NameAr = "DevCare ربع سنوي",
                Tier = "DevCare",
                BillingCycle = "Quarterly",
                Price = DevCareQuarterly,
                MonthlyEquivalent = DevCareQuarterlyMonthly,
                ImageUrl = "images/services/devcare.svg",
                Published = true,
                SortOrder = 1
            },
            new()
            {
                Id = "devcare-annual",
                Name = "DevCare Annual",
                NameAr = "DevCare سنوي",
                Tier = "DevCare",
                BillingCycle = "Annual",
                Price = DevCareAnnual,
                MonthlyEquivalent = DevCareAnnualMonthly,
                SavingsText = $"Saves {MonthsSaved(DevCareQuarterly, DevCareAnnual)} months ({Money(DevCareQuarterlySavings)})",
                SavingsTextAr = $"توفر {ArabicMonthsSaved(DevCareQuarterly, DevCareAnnual)} ({Money(DevCareQuarterlySavings)})",
                Badge = $"Best Value · Saves {MonthsSaved(DevCareQuarterly, DevCareAnnual)} months ({Money(DevCareQuarterlySavings)})",
                BadgeAr = $"أفضل قيمة · توفر {ArabicMonthsSaved(DevCareQuarterly, DevCareAnnual)} ({Money(DevCareQuarterlySavings)})",
                ImageUrl = "images/services/devcare.svg",
                Published = true,
                SortOrder = 2
            },
            new()
            {
                Id = "devcare-plus-quarterly",
                Name = "DevCare Plus Quarterly",
                NameAr = "DevCare Plus ربع سنوي",
                Tier = "DevCare Plus",
                BillingCycle = "Quarterly",
                Price = DevCarePlusQuarterly,
                MonthlyEquivalent = DevCarePlusQuarterlyMonthly,
                ImageUrl = "images/services/devcare-plus.svg",
                Published = true,
                SortOrder = 3
            },
            new()
            {
                Id = "devcare-plus-annual",
                Name = "DevCare Plus Annual",
                NameAr = "DevCare Plus سنوي",
                Tier = "DevCare Plus",
                BillingCycle = "Annual",
                Price = DevCarePlusAnnual,
                MonthlyEquivalent = DevCarePlusAnnualMonthly,
                SavingsText = $"Saves {MonthsSaved(DevCarePlusQuarterly, DevCarePlusAnnual)} months ({Money(DevCarePlusQuarterlySavings)})",
                SavingsTextAr = $"توفر {ArabicMonthsSaved(DevCarePlusQuarterly, DevCarePlusAnnual)} ({Money(DevCarePlusQuarterlySavings)})",
                Badge = $"Best Value · Saves {MonthsSaved(DevCarePlusQuarterly, DevCarePlusAnnual)} months ({Money(DevCarePlusQuarterlySavings)})",
                BadgeAr = $"أفضل قيمة · توفر {ArabicMonthsSaved(DevCarePlusQuarterly, DevCarePlusAnnual)} ({Money(DevCarePlusQuarterlySavings)})",
                ImageUrl = "images/services/devcare-plus.svg",
                Published = true,
                SortOrder = 4
            }
        ];
    }
}
