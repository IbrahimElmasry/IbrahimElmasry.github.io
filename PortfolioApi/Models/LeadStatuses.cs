namespace PortfolioApi.Models;

public static class LeadStatuses
{
    public const string New = "New";
    public const string Contacted = "Contacted";
    public const string Archived = "Archived";

    public static readonly string[] All = [New, Contacted, Archived];

    public static bool IsValid(string? status) =>
        !string.IsNullOrWhiteSpace(status) &&
        All.Contains(status, StringComparer.OrdinalIgnoreCase);

    public static string Normalize(string status) =>
        All.First(s => string.Equals(s, status, StringComparison.OrdinalIgnoreCase));
}
