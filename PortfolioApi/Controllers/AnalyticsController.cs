using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using PortfolioApi.Data;
using PortfolioApi.Security;

namespace PortfolioApi.Controllers;

[ApiController]
public sealed class AnalyticsController(PortfolioDbContext db) : ControllerBase
{
    [HttpPost("/api/analytics/pageview")]
    [EnableRateLimiting("analytics")]
    public async Task<IActionResult> TrackPageView([FromBody] PageViewTrackRequest? request, CancellationToken ct)
    {
        // Privacy-first: respect Do Not Track header without storing anything
        if (Request.Headers.TryGetValue("DNT", out var dntValues)
            && string.Equals(dntValues.ToString().Trim(), "1", StringComparison.Ordinal))
        {
            return NoContent();
        }

        var normalizedRoute = NormalizeRoute(request?.Route);
        if (normalizedRoute is null)
        {
            return BadRequest(new { error = "Route must start with '/'." });
        }

        var todayUtc = DateOnly.FromDateTime(DateTime.UtcNow);

        // Atomic SQL Server upsert — zero IP, zero cookies, zero user-agent, zero PII
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            MERGE [PageViewDailies] WITH (HOLDLOCK) AS target
            USING (SELECT {normalizedRoute} AS [Route], {todayUtc} AS [DateUtc]) AS source
            ON target.[Route] = source.[Route] AND target.[DateUtc] = source.[DateUtc]
            WHEN MATCHED THEN
                UPDATE SET [Views] = target.[Views] + 1
            WHEN NOT MATCHED THEN
                INSERT ([Route], [DateUtc], [Views]) VALUES (source.[Route], source.[DateUtc], 1);
            """, ct);

        return NoContent();
    }

    [HttpGet("/api/admin/analytics/summary")]
    [AdminApiKey]
    [EnableRateLimiting("admin")]
    public async Task<ActionResult<AnalyticsSummaryResponse>> GetSummary(CancellationToken ct)
    {
        var todayUtc = DateOnly.FromDateTime(DateTime.UtcNow);
        var from7Days = todayUtc.AddDays(-6);
        var from30Days = todayUtc.AddDays(-29);

        var rows = await db.PageViewDailies.AsNoTracking()
            .Where(x => x.DateUtc >= from30Days && x.DateUtc <= todayUtc)
            .ToListAsync(ct);

        var todayViews = rows.Where(x => x.DateUtc == todayUtc).Sum(x => x.Views);
        var last7DaysViews = rows.Where(x => x.DateUtc >= from7Days).Sum(x => x.Views);
        var last30DaysViews = rows.Sum(x => x.Views);

        var topPages = rows
            .GroupBy(x => x.Route, StringComparer.OrdinalIgnoreCase)
            .Select(g => new TopPageItem(g.Key, g.Sum(x => x.Views)))
            .OrderByDescending(x => x.Views)
            .ThenBy(x => x.Route, StringComparer.OrdinalIgnoreCase)
            .Take(20)
            .ToList();

        var viewsByDate = rows
            .GroupBy(x => x.DateUtc)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Views));

        var dailyTrend = new List<DailyTrendItem>(30);
        for (var d = from30Days; d <= todayUtc; d = d.AddDays(1))
        {
            dailyTrend.Add(new DailyTrendItem(d.ToString("yyyy-MM-dd"), viewsByDate.GetValueOrDefault(d, 0)));
        }

        return Ok(new AnalyticsSummaryResponse(
            todayViews,
            last7DaysViews,
            last30DaysViews,
            topPages,
            dailyTrend,
            DateTime.UtcNow));
    }

    private static string? NormalizeRoute(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;

        var route = raw.Trim();

        // Strip fragment and query string
        var hashIdx = route.IndexOf('#');
        if (hashIdx >= 0) route = route[..hashIdx];

        var queryIdx = route.IndexOf('?');
        if (queryIdx >= 0) route = route[..queryIdx];

        if (string.IsNullOrEmpty(route) || !route.StartsWith('/'))
        {
            return null;
        }

        while (route.Length > 1 && route.EndsWith('/'))
        {
            route = route[..^1];
        }

        route = route.ToLowerInvariant();
        if (route.Length > 200)
        {
            route = route[..200];
        }

        return route;
    }
}

public sealed class PageViewTrackRequest
{
    public string Route { get; set; } = "/";
}

public sealed record TopPageItem(string Route, int Views);

public sealed record DailyTrendItem(string DateUtc, int Views);

public sealed record AnalyticsSummaryResponse(
    int TodayViews,
    int Last7DaysViews,
    int Last30DaysViews,
    IReadOnlyList<TopPageItem> TopPages,
    IReadOnlyList<DailyTrendItem> DailyTrend,
    DateTime GeneratedAtUtc);
