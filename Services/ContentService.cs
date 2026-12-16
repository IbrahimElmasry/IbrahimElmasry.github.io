using System.Net.Http.Json;
using System.Text.Json;
using PortfolioApp.Models;

namespace PortfolioApp.Services;

public sealed class ContentService(HttpClient http, Microsoft.AspNetCore.Components.NavigationManager navigation)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web) { WriteIndented = true };
    private static readonly TimeSpan ApiTimeout = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan RetryApiAfter = TimeSpan.FromSeconds(30);
    private Profile? _bundledProfile;
    private string? _apiBaseUrl;
    private DateTimeOffset _apiUnavailableUntil;

    public Task<List<Project>> GetProjectsAsync() => ReadAsync<List<Project>>("projects", "data/projects.json");
    public Task<List<Experience>> GetExperienceAsync() => ReadAsync<List<Experience>>("experience", "data/experience.json");
    public Task<List<Skill>> GetSkillsAsync() => ReadAsync<List<Skill>>("skills", "data/skills.json");
    public async Task<Profile> GetProfileAsync()
    {
        var profile = await ReadAsync<Profile>("profile", "data/profile.json");
        if (!string.IsNullOrWhiteSpace(profile.ApiBaseUrl)) _apiBaseUrl = profile.ApiBaseUrl.TrimEnd('/');
        return profile;
    }

    public Task<List<ServiceItem>> GetServicesAsync() => ReadAsync<List<ServiceItem>>("services", "data/services.json");
    public Task<List<FaqItem>> GetFaqsAsync() => ReadAsync<List<FaqItem>>("faqs", "data/faqs.json");
    public Task<List<ProcessStep>> GetProcessStepsAsync() => ReadAsync<List<ProcessStep>>("process", "data/process.json");
    public Task<List<Testimonial>> GetTestimonialsAsync() => ReadAsync<List<Testimonial>>("testimonials", "data/testimonials.json");
    public Task<List<Certificate>> GetCertificatesAsync() => ReadAsync<List<Certificate>>("certificates", "data/certificates.json");
    public Task<DevCarePricing> GetDevCarePricingAsync() => ReadAsync<DevCarePricing>("devcare-pricing", "data/devcare-pricing.json");
    public Task<List<ArticleItem>> GetArticleIndexAsync() => ReadAsync<List<ArticleItem>>("articles-index", "content/articles/index.json");

    public async Task<string> GetArticleMarkdownAsync(string fallbackPath)
    {
        var fileName = fallbackPath.Split('/').Last().Split('?')[0].ToLowerInvariant();
        var key = fileName switch
        {
            "deverp-wal.md" => "article-deverp-wal",
            "efcore-tuning.md" => "article-efcore-tuning",
            "clean-architecture.md" => "article-clean-architecture",
            _ => ""
        };

        return string.IsNullOrEmpty(key)
            ? await ReadBundledTextAsync(fallbackPath)
            : await ReadTextDocumentAsync(key, fallbackPath);
    }

    public Task<string> GetRawAsync(string path) => ReadBundledTextAsync(path);
    public string Serialize<T>(T value) => JsonSerializer.Serialize(value, JsonOptions);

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

        return await ReadBundledJsonAsync<T>(fallbackPath);
    }

    private async Task<string> ReadTextDocumentAsync(string key, string fallbackPath)
    {
        try
        {
            return await ReadApiDocumentAsync(key);
        }
        catch (Exception ex) when (IsContentSourceFailure(ex))
        {
            _apiUnavailableUntil = DateTimeOffset.UtcNow.Add(RetryApiAfter);
            return await ReadBundledTextAsync(fallbackPath);
        }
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

        _bundledProfile ??= await ReadBundledJsonAsync<Profile>("data/profile.json");
        _apiBaseUrl = string.IsNullOrWhiteSpace(_bundledProfile.ApiBaseUrl)
            ? "https://ibrahimtarek-api.runasp.net"
            : _bundledProfile.ApiBaseUrl.TrimEnd('/');
        return EnsureTrailingSlash(_apiBaseUrl);
    }

    private async Task<T> ReadBundledJsonAsync<T>(string path)
    {
        try
        {
            var url = new Uri(new Uri(navigation.BaseUri), AddFallbackVersion(path)).ToString();
            return await http.GetFromJsonAsync<T>(url) ?? Activator.CreateInstance<T>()!;
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or TaskCanceledException)
        {
            return Activator.CreateInstance<T>()!;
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

    private static bool IsContentSourceFailure(Exception ex) =>
        ex is HttpRequestException or JsonException or TaskCanceledException or UriFormatException;

    private static string AddFallbackVersion(string path) =>
        path.Contains('?') ? path : $"{path}?v=20261216-content-admin";

    private static string EnsureTrailingSlash(string value) => value.EndsWith('/') ? value : value + "/";
}

public sealed class DevCarePricing
{
    public decimal DevCareQuarterly { get; set; } = 90;
    public decimal DevCareAnnual { get; set; } = 300;
    public decimal DevCarePlusQuarterly { get; set; } = 120;
    public decimal DevCarePlusAnnual { get; set; } = 400;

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
}
