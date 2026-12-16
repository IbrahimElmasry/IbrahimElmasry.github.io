using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PortfolioApi.Data;
using PortfolioApi.Services;

namespace PortfolioApi.Controllers;

[ApiController]
[Route("api/content")]
public sealed class SiteContentController(PortfolioDbContext db) : ControllerBase
{
    [HttpGet("{key}")]
    public async Task<IActionResult> Get(string key, CancellationToken ct)
    {
        var normalized = SiteContentCatalog.NormalizeKey(key);
        if (!SiteContentCatalog.TryGetContentType(normalized, out _)) return NotFound();

        var document = await db.SiteContentDocuments.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Key == normalized, ct);
        if (document is null) return NotFound();

        Response.Headers.CacheControl = "no-store, max-age=0";
        return Content(document.Content, document.ContentType, Encoding.UTF8);
    }
}
