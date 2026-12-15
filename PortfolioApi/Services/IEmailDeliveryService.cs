using System.Net;
using PortfolioApi.Models;

namespace PortfolioApi.Services;

public interface IEmailDeliveryService
{
    bool IsConfigured { get; }

    Task SendLeadNotificationAsync(
        string idempotencyKey,
        string leadType,
        string subject,
        string name,
        string email,
        string phone,
        string details,
        CancellationToken ct);

    Task SendTestEmailAsync(string subject, string content, Guid requestId, CancellationToken ct);

    Task SendEmailAsync(ResendEmail message, string idempotencyKey, CancellationToken ct);

    string CreateUnsubscribeSignature(int subscriberId);

    bool VerifyUnsubscribeSignature(int subscriberId, string signature);

}

public sealed record ResendEmail(
    string To,
    string Subject,
    string Html,
    string Text,
    IReadOnlyDictionary<string, string>? Headers = null);

public sealed class ResendApiException(HttpStatusCode statusCode) : Exception("Resend rejected the email request.")
{
    public HttpStatusCode StatusCode { get; } = statusCode;
}
