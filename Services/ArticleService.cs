using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using PortfolioApp.Models;

namespace PortfolioApp.Services;

public sealed class ArticleService(ContentService content)
{
    private const string ContentBasePath = "content/articles/";

    private List<ArticleItem>? _cachedIndex;
    private readonly Dictionary<string, ArticleItem> _cachedArticles = new(StringComparer.OrdinalIgnoreCase);

    public async Task<List<ArticleItem>> GetPublishedArticlesAsync()
    {
        if (_cachedIndex is null)
        {
            try
            {
                var items = await content.GetArticleIndexAsync();
                _cachedIndex = items
                    .Where(a => !a.Draft && !string.IsNullOrWhiteSpace(a.Slug))
                    .OrderByDescending(a => a.SortDate)
                    .ToList();
            }
            catch (HttpRequestException)
            {
                _cachedIndex = [];
            }
            catch (JsonException)
            {
                _cachedIndex = [];
            }
        }

        return _cachedIndex;
    }

    public async Task<ArticleItem?> GetArticleBySlugAsync(string slug)
    {
        if (string.IsNullOrWhiteSpace(slug))
            return null;

        var normalizedSlug = slug.Trim();
        if (_cachedArticles.TryGetValue(normalizedSlug, out var cached))
            return cached;

        var published = await GetPublishedArticlesAsync();
        var meta = published.FirstOrDefault(a =>
            a.Slug.Equals(normalizedSlug, StringComparison.OrdinalIgnoreCase));

        // Drafts or unknown slugs never open via direct URL.
        if (meta is null || meta.Draft)
            return null;

        var fileName = string.IsNullOrWhiteSpace(meta.File) ? $"{meta.Slug}.md" : meta.File;
        var rawMarkdown = await content.GetArticleMarkdownBySlugAsync(meta.Slug, $"{ContentBasePath}{fileName}");
        if (string.IsNullOrWhiteSpace(rawMarkdown)) return null;

        var (frontMatter, body) = ParseFrontMatter(rawMarkdown);

        // Enforce draft: true even if set inside the Markdown file itself.
        if (frontMatter.TryGetValue("draft", out var draftVal) &&
            draftVal.Equals("true", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var article = new ArticleItem
        {
            Slug = GetFrontMatterValue(frontMatter, "slug", meta.Slug),
            File = fileName,
            Title = GetFrontMatterValue(frontMatter, "title", meta.Title),
            Date = GetFrontMatterValue(frontMatter, "date", meta.Date),
            Category = GetFrontMatterValue(frontMatter, "category", meta.Category),
            Description = GetFrontMatterValue(frontMatter, "description", meta.Description),
            Cover = GetFrontMatterValue(frontMatter, "cover", meta.Cover),
            ReadingTime = GetFrontMatterValue(frontMatter, "readingTime", meta.ReadingTime),
            Draft = false,
            HtmlContent = RenderMarkdownToHtml(body, content.ResolveMediaUrl)
        };

        _cachedArticles[normalizedSlug] = article;
        return article;
    }

    public async Task<List<ArticleItem>> GetRelatedArticlesAsync(ArticleItem current, int count = 2)
    {
        var published = await GetPublishedArticlesAsync();
        return published
            .Where(a => !a.Slug.Equals(current.Slug, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(a => a.Category.Equals(current.Category, StringComparison.OrdinalIgnoreCase))
            .ThenByDescending(a => a.SortDate)
            .Take(count)
            .ToList();
    }

    public static string FormatDisplayDate(string rawDate, bool isArabic)
    {
        if (string.IsNullOrWhiteSpace(rawDate))
            return "";

        if (DateTime.TryParseExact(
                rawDate.Trim(),
                ["yyyy-MM-dd", "yyyy-MM"],
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var dt))
        {
            var culture = isArabic ? new CultureInfo("ar-EG") : CultureInfo.InvariantCulture;
            if (rawDate.Trim().Length == 7 || dt.Day == 1)
            {
                return dt.ToString("MMMM yyyy", culture);
            }
            return isArabic
                ? dt.ToString("d MMMM yyyy", culture)
                : dt.ToString("MMM d, yyyy", culture);
        }

        return rawDate;
    }

    public static string FormatReadingTime(string readingTime, bool isArabic)
    {
        if (string.IsNullOrWhiteSpace(readingTime))
            return "";

        if (!isArabic)
            return readingTime;

        var match = Regex.Match(readingTime, @"(\d+)");
        if (match.Success && int.TryParse(match.Groups[1].Value, out var minutes))
        {
            return minutes <= 10
                ? $"{minutes} دقائق قراءة"
                : $"{minutes} دقيقة قراءة";
        }

        return readingTime;
    }

    private static string GetFrontMatterValue(Dictionary<string, string> fm, string key, string fallback)
    {
        return fm.TryGetValue(key, out var val) && !string.IsNullOrWhiteSpace(val) ? val : fallback;
    }

    private static (Dictionary<string, string> FrontMatter, string Body) ParseFrontMatter(string markdown)
    {
        var fm = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var normalized = markdown.Replace("\r\n", "\n").TrimStart('\uFEFF');

        if (!normalized.StartsWith("---\n", StringComparison.Ordinal))
            return (fm, normalized);

        var endIndex = normalized.IndexOf("\n---\n", 4, StringComparison.Ordinal);
        if (endIndex < 0)
        {
            if (normalized.EndsWith("\n---", StringComparison.Ordinal))
                endIndex = normalized.Length - 4;
            else
                return (fm, normalized);
        }

        var yamlBlock = normalized[4..endIndex];
        var bodyStart = Math.Min(endIndex + 5, normalized.Length);
        var body = normalized[bodyStart..].TrimStart('\n');

        foreach (var rawLine in yamlBlock.Split('\n'))
        {
            var line = rawLine.Trim();
            if (string.IsNullOrEmpty(line) || line.StartsWith('#'))
                continue;

            var colonIndex = line.IndexOf(':');
            if (colonIndex <= 0)
                continue;

            var key = line[..colonIndex].Trim();
            var value = line[(colonIndex + 1)..].Trim();

            if (value.Length >= 2 &&
                ((value.StartsWith('"') && value.EndsWith('"')) ||
                 (value.StartsWith('\'') && value.EndsWith('\''))))
            {
                value = value[1..^1];
            }

            fm[key] = value.Replace("\\\"", "\"");
        }

        return (fm, body);
    }

    public static string RenderMarkdownToHtml(string markdown, Func<string?, string>? resolveMediaUrl = null)
    {
        if (string.IsNullOrWhiteSpace(markdown))
            return "";

        var lines = markdown.Replace("\r\n", "\n").Split('\n');
        var sb = new StringBuilder();
        var paragraphLines = new List<string>();
        var isFirstParagraph = true;
        var inUnorderedList = false;
        var inOrderedList = false;
        var inBlockquote = false;
        var inCodeBlock = false;
        var codeLang = "";
        var codeLines = new List<string>();

        string ResolveImg(string rawSrc)
        {
            var sanitized = SanitizeUrl(rawSrc);
            if (string.IsNullOrEmpty(sanitized))
                return "";
            return resolveMediaUrl is null ? sanitized : resolveMediaUrl(sanitized);
        }

        void FlushParagraph()
        {
            if (paragraphLines.Count == 0)
                return;

            var joined = string.Join(" ", paragraphLines).Trim();
            paragraphLines.Clear();
            if (string.IsNullOrEmpty(joined))
                return;

            var standaloneImg = Regex.Match(joined, @"^!\[([^\]]*)\]\(([^)\s]+)\)$");
            if (standaloneImg.Success)
            {
                var alt = WebUtility.HtmlEncode(standaloneImg.Groups[1].Value);
                var src = ResolveImg(standaloneImg.Groups[2].Value);
                if (!string.IsNullOrEmpty(src))
                {
                    sb.Append("<figure class=\"article-figure\">");
                    sb.Append($"<img src=\"{WebUtility.HtmlEncode(src)}\" alt=\"{alt}\" loading=\"lazy\" />");
                    if (!string.IsNullOrWhiteSpace(alt))
                        sb.Append($"<figcaption>{alt}</figcaption>");
                    sb.Append("</figure>\n");
                }
                return;
            }

            var classAttr = isFirstParagraph ? " class=\"lead\"" : "";
            isFirstParagraph = false;
            sb.Append($"<p{classAttr}>{FormatInline(joined, resolveMediaUrl)}</p>\n");
        }

        void CloseLists()
        {
            if (inUnorderedList)
            {
                sb.Append("</ul>\n");
                inUnorderedList = false;
            }
            if (inOrderedList)
            {
                sb.Append("</ol>\n");
                inOrderedList = false;
            }
        }

        void CloseBlockquote()
        {
            if (inBlockquote)
            {
                sb.Append("</blockquote>\n");
                inBlockquote = false;
            }
        }

        for (var i = 0; i < lines.Length; i++)
        {
            var rawLine = lines[i];
            var trimmed = rawLine.Trim();

            // Fenced code blocks
            if (trimmed.StartsWith("```", StringComparison.Ordinal))
            {
                if (!inCodeBlock)
                {
                    FlushParagraph();
                    CloseLists();
                    CloseBlockquote();
                    inCodeBlock = true;
                    codeLang = trimmed[3..].Trim().ToLowerInvariant();
                    codeLines.Clear();
                }
                else
                {
                    inCodeBlock = false;
                    var encodedCode = WebUtility.HtmlEncode(string.Join("\n", codeLines));
                    var displayLang = string.IsNullOrWhiteSpace(codeLang) ? "code" : WebUtility.HtmlEncode(codeLang);
                    var classAttr = string.IsNullOrWhiteSpace(codeLang) ? "" : $" class=\"language-{displayLang}\"";

                    sb.Append("<div class=\"article-code-block\">");
                    sb.Append("<div class=\"article-code-header\">");
                    sb.Append($"<span class=\"article-code-lang\">{displayLang}</span>");
                    sb.Append("<button type=\"button\" class=\"article-code-copy\" data-copy-code=\"true\">Copy</button>");
                    sb.Append("</div>");
                    sb.Append($"<pre><code{classAttr}>{encodedCode}</code></pre>");
                    sb.Append("</div>\n");

                    codeLang = "";
                    codeLines.Clear();
                }
                continue;
            }

            if (inCodeBlock)
            {
                codeLines.Add(rawLine);
                continue;
            }

            // Blank line
            if (string.IsNullOrWhiteSpace(trimmed))
            {
                FlushParagraph();
                CloseLists();
                CloseBlockquote();
                continue;
            }

            // Horizontal rule
            if (Regex.IsMatch(trimmed, @"^(\-{3,}|\*{3,}|_{3,})$"))
            {
                FlushParagraph();
                CloseLists();
                CloseBlockquote();
                sb.Append("<hr />\n");
                continue;
            }

            // Headings
            var headingMatch = Regex.Match(trimmed, @"^(#{1,6})\s+(.+)$");
            if (headingMatch.Success)
            {
                FlushParagraph();
                CloseLists();
                CloseBlockquote();
                var level = headingMatch.Groups[1].Value.Length;
                var headingText = headingMatch.Groups[2].Value.Trim();
                var slugId = CreateHeadingSlug(headingText);
                sb.Append($"<h{level} id=\"{slugId}\">{FormatInline(headingText)}</h{level}>\n");
                continue;
            }

            // Blockquote
            if (trimmed.StartsWith("> ", StringComparison.Ordinal) || trimmed == ">")
            {
                FlushParagraph();
                CloseLists();
                if (!inBlockquote)
                {
                    sb.Append("<blockquote>\n");
                    inBlockquote = true;
                }
                var quoteText = trimmed.Length > 1 ? trimmed[1..].Trim() : "";
                if (!string.IsNullOrEmpty(quoteText))
                    sb.Append($"<p>{FormatInline(quoteText)}</p>\n");
                continue;
            }
            else if (inBlockquote)
            {
                CloseBlockquote();
            }

            // Unordered list
            var ulMatch = Regex.Match(trimmed, @"^[-*+]\s+(.+)$");
            if (ulMatch.Success)
            {
                FlushParagraph();
                if (inOrderedList)
                {
                    sb.Append("</ol>\n");
                    inOrderedList = false;
                }
                if (!inUnorderedList)
                {
                    sb.Append("<ul>\n");
                    inUnorderedList = true;
                }
                sb.Append($"<li>{FormatInline(ulMatch.Groups[1].Value)}</li>\n");
                continue;
            }

            // Ordered list
            var olMatch = Regex.Match(trimmed, @"^\d+\.\s+(.+)$");
            if (olMatch.Success)
            {
                FlushParagraph();
                if (inUnorderedList)
                {
                    sb.Append("</ul>\n");
                    inUnorderedList = false;
                }
                if (!inOrderedList)
                {
                    sb.Append("<ol>\n");
                    inOrderedList = true;
                }
                sb.Append($"<li>{FormatInline(olMatch.Groups[1].Value)}</li>\n");
                continue;
            }

            CloseLists();
            paragraphLines.Add(trimmed);
        }

        FlushParagraph();
        CloseLists();
        CloseBlockquote();

        return sb.ToString();
    }

    private static string FormatInline(string text, Func<string?, string>? resolveMediaUrl = null)
    {
        // Protect inline code spans first so inner markdown characters are untouched.
        var codeSpans = new List<string>();
        var protectedText = Regex.Replace(text, @"`([^`]+)`", m =>
        {
            var token = $"\u0001CODE{codeSpans.Count}\u0002";
            codeSpans.Add($"<code>{WebUtility.HtmlEncode(m.Groups[1].Value)}</code>");
            return token;
        });

        var encoded = WebUtility.HtmlEncode(protectedText);

        // Inline images: ![alt](url)
        encoded = Regex.Replace(encoded, @"!\[([^\]]*)\]\(([^)\s]+)\)", m =>
        {
            var alt = m.Groups[1].Value;
            var rawSrc = SanitizeUrl(WebUtility.HtmlDecode(m.Groups[2].Value));
            var src = string.IsNullOrEmpty(rawSrc)
                ? ""
                : (resolveMediaUrl is null ? rawSrc : resolveMediaUrl(rawSrc));
            return string.IsNullOrEmpty(src)
                ? alt
                : $"<img src=\"{WebUtility.HtmlEncode(src)}\" alt=\"{alt}\" loading=\"lazy\" />";
        });

        // Links: [text](url)
        encoded = Regex.Replace(encoded, @"\[([^\]]+)\]\(([^)\s]+)\)", m =>
        {
            var label = m.Groups[1].Value;
            var href = SanitizeUrl(WebUtility.HtmlDecode(m.Groups[2].Value));
            if (string.IsNullOrEmpty(href))
                return label;

            var external = href.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                           href.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
            var attrs = external ? " target=\"_blank\" rel=\"noreferrer\"" : "";
            return $"<a href=\"{WebUtility.HtmlEncode(href)}\"{attrs}>{label}</a>";
        });

        // Bold + Italic
        encoded = Regex.Replace(encoded, @"\*\*\*(.+?)\*\*\*", "<strong><em>$1</em></strong>");
        // Bold
        encoded = Regex.Replace(encoded, @"\*\*(.+?)\*\*", "<strong>$1</strong>");
        // Italic
        encoded = Regex.Replace(encoded, @"(?<!\*)\*(?!\*)(.+?)(?<!\*)\*(?!\*)", "<em>$1</em>");

        // Restore inline code spans
        for (var i = 0; i < codeSpans.Count; i++)
        {
            encoded = encoded.Replace($"\u0001CODE{i}\u0002", codeSpans[i], StringComparison.Ordinal);
        }

        return encoded;
    }

    private static string SanitizeUrl(string url)
    {
        var trimmed = url.Trim();
        if (trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
            trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            trimmed.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase) ||
            trimmed.StartsWith('/') ||
            trimmed.StartsWith('#'))
        {
            return trimmed;
        }
        return "";
    }

    private static string CreateHeadingSlug(string heading)
    {
        var slug = Regex.Replace(heading.ToLowerInvariant(), @"[^a-z0-9\s-]", "");
        slug = Regex.Replace(slug, @"\s+", "-").Trim('-');
        return string.IsNullOrEmpty(slug) ? "section" : slug;
    }
}
