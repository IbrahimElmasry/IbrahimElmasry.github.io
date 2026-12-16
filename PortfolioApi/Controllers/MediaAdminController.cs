using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PortfolioApi.Security;

namespace PortfolioApi.Controllers;

[ApiController]
[Route("api/admin/media")]
[AdminApiKey]
[EnableRateLimiting("admin")]
public sealed partial class MediaAdminController(IWebHostEnvironment env) : ControllerBase
{
    private const long MaxFileSizeBytes = 2 * 1024 * 1024; // 2 MB

    private static readonly Dictionary<string, string> ExtensionToMime = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".png"] = "image/png",
        [".webp"] = "image/webp"
    };

    [GeneratedRegex("^[a-zA-Z0-9][a-zA-Z0-9._-]{0,120}$", RegexOptions.Compiled)]
    private static partial Regex SafeFileNamePattern();

    [HttpGet]
    public ActionResult<IReadOnlyList<MediaFileInfo>> List()
    {
        var uploadsDir = EnsureUploadsDirectory();
        var files = new DirectoryInfo(uploadsDir)
            .EnumerateFiles()
            .Where(f => ExtensionToMime.ContainsKey(f.Extension))
            .OrderByDescending(f => f.LastWriteTimeUtc)
            .Select(f => new MediaFileInfo(
                f.Name,
                $"/uploads/{f.Name}",
                f.Length,
                ExtensionToMime[f.Extension],
                f.LastWriteTimeUtc))
            .ToList();

        return Ok(files);
    }

    [HttpPost("upload")]
    [RequestSizeLimit(2_200_000)]
    public async Task<ActionResult<MediaFileInfo>> Upload(IFormFile? file, CancellationToken ct)
    {
        if (file is null || file.Length <= 0)
        {
            return BadRequest(new { error = "Select an image file to upload." });
        }

        if (file.Length > MaxFileSizeBytes)
        {
            return BadRequest(new { error = "File exceeds the 2 MB maximum size limit." });
        }

        var rawExt = Path.GetExtension(file.FileName ?? "").ToLowerInvariant();
        if (!ExtensionToMime.TryGetValue(rawExt, out var expectedMime))
        {
            return BadRequest(new { error = "Unsupported file type. Allowed formats: JPEG, PNG, and WebP." });
        }

        // Read header bytes and verify magic bytes match the declared extension
        var header = new byte[12];
        int bytesRead;
        await using (var inspectStream = file.OpenReadStream())
        {
            bytesRead = await inspectStream.ReadAsync(header.AsMemory(0, header.Length), ct);
        }

        var detectedMime = DetectImageMime(header, bytesRead);
        if (detectedMime is null || !string.Equals(detectedMime, expectedMime, StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new { error = "File content does not match a valid JPEG, PNG, or WebP image." });
        }

        var normalizedExt = rawExt == ".jpeg" ? ".jpg" : rawExt;
        var safeFileName = $"{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..8]}{normalizedExt}";

        var uploadsDir = EnsureUploadsDirectory();
        var destinationPath = Path.Combine(uploadsDir, safeFileName);
        var fullUploadsDir = Path.GetFullPath(uploadsDir) + Path.DirectorySeparatorChar;
        var fullDest = Path.GetFullPath(destinationPath);
        if (!fullDest.StartsWith(fullUploadsDir, StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new { error = "Invalid destination path." });
        }

        await using (var output = System.IO.File.Create(fullDest))
        {
            await file.CopyToAsync(output, ct);
        }

        var info = new MediaFileInfo(
            safeFileName,
            $"/uploads/{safeFileName}",
            file.Length,
            detectedMime,
            DateTime.UtcNow);

        return StatusCode(StatusCodes.Status201Created, info);
    }

    [HttpDelete("{fileName}")]
    public IActionResult Delete(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName)
            || !SafeFileNamePattern().IsMatch(fileName)
            || !string.Equals(Path.GetFileName(fileName), fileName, StringComparison.Ordinal)
            || !ExtensionToMime.ContainsKey(Path.GetExtension(fileName)))
        {
            return BadRequest(new { error = "Invalid file name." });
        }

        var uploadsDir = EnsureUploadsDirectory();
        var fullUploadsDir = Path.GetFullPath(uploadsDir) + Path.DirectorySeparatorChar;
        var targetPath = Path.GetFullPath(Path.Combine(uploadsDir, fileName));
        if (!targetPath.StartsWith(fullUploadsDir, StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new { error = "Invalid file path." });
        }

        if (!System.IO.File.Exists(targetPath))
        {
            return NotFound();
        }

        System.IO.File.Delete(targetPath);
        return NoContent();
    }

    private string EnsureUploadsDirectory()
    {
        var webRoot = string.IsNullOrWhiteSpace(env.WebRootPath)
            ? Path.Combine(env.ContentRootPath, "wwwroot")
            : env.WebRootPath;
        var uploadsDir = Path.Combine(webRoot, "uploads");
        Directory.CreateDirectory(uploadsDir);
        return uploadsDir;
    }

    private static string? DetectImageMime(byte[] header, int length)
    {
        // JPEG: FF D8 FF
        if (length >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
        {
            return "image/jpeg";
        }

        // PNG: 89 50 4E 47 0D 0A 1A 0A
        if (length >= 8
            && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47
            && header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A)
        {
            return "image/png";
        }

        // WebP: RIFF....WEBP
        if (length >= 12
            && header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46
            && header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50)
        {
            return "image/webp";
        }

        return null;
    }
}

public sealed record MediaFileInfo(
    string FileName,
    string Url,
    long SizeBytes,
    string ContentType,
    DateTime UploadedAtUtc);
