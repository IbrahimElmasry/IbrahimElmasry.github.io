using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;

namespace PortfolioApi.Services;

public sealed class ResendEmailDeliveryService(
    HttpClient httpClient,
    IConfiguration configuration) : IEmailDeliveryService
{
    private const string SenderAddress = "contact@ibrahimtarek.dev";
    private const string Sender = "Ibrahim Tarek <contact@ibrahimtarek.dev>";

    public bool IsConfigured => !string.IsNullOrWhiteSpace(configuration["Resend:ApiKey"]);

    public Task SendLeadNotificationAsync(
        string idempotencyKey,
        string leadType,
        string subject,
        string name,
        string email,
        string phone,
        string details,
        CancellationToken ct)
    {
        var html = EmailTemplateRenderer.LeadNotification(leadType, name, email, phone, details);
        var text = $"New {leadType} received through ibrahimtarek.dev\n\nName: {name}\nEmail: {email}\nPhone: {phone}\n\n{details}";

        return SendRequestAsync(
            "emails",
            new
            {
                from = Sender,
                to = new[] { SenderAddress },
                reply_to = SenderAddress,
                subject,
                html,
                text
            },
            $"lead-notification-{idempotencyKey}",
            ct);
    }

    public Task SendTestEmailAsync(string subject, string content, Guid requestId, CancellationToken ct)
    {
        var html = EmailTemplateRenderer.Campaign(subject, content, unsubscribeUrl: null, isTest: true);
        var text = $"{subject}\n\n{content}\n\nThis is a test email sent only to {SenderAddress}.";

        return SendRequestAsync(
            "emails",
            new
            {
                from = Sender,
                to = new[] { SenderAddress },
                reply_to = SenderAddress,
                subject = $"[Test] {subject}",
                html,
                text
            },
            $"newsletter-test-{requestId:N}",
            ct);
    }

    public Task SendEmailAsync(ResendEmail message, string idempotencyKey, CancellationToken ct)
    {
        return SendRequestAsync(
            "emails",
            new
            {
                from = Sender,
                to = new[] { message.To },
                reply_to = SenderAddress,
                subject = message.Subject,
                html = message.Html,
                text = message.Text,
                headers = message.Headers
            },
            idempotencyKey,
            ct);
    }

    public string CreateUnsubscribeSignature(int subscriberId)
    {
        var signature = ComputeSignature(subscriberId);
        return Convert.ToBase64String(signature).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    public bool VerifyUnsubscribeSignature(int subscriberId, string signature)
    {
        try
        {
            var normalized = signature.Replace('-', '+').Replace('_', '/');
            normalized = normalized.PadRight(normalized.Length + (4 - normalized.Length % 4) % 4, '=');
            var supplied = Convert.FromBase64String(normalized);
            var expected = ComputeSignature(subscriberId);
            return supplied.Length == expected.Length && CryptographicOperations.FixedTimeEquals(supplied, expected);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private byte[] ComputeSignature(int subscriberId)
    {
        var apiKey = configuration["Resend:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException("Resend API key is not configured.");
        }

        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(apiKey));
        return hmac.ComputeHash(Encoding.UTF8.GetBytes($"newsletter-unsubscribe:{subscriberId}"));
    }

    private async Task SendRequestAsync(string path, object payload, string idempotencyKey, CancellationToken ct)
    {
        using var request = await CreateAuthenticatedRequestAsync(HttpMethod.Post, path, ct);
        request.Content = JsonContent.Create(payload);
        request.Headers.TryAddWithoutValidation("Idempotency-Key", idempotencyKey);

        using var response = await httpClient.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
        {
            throw new ResendApiException(response.StatusCode);
        }
    }

    private Task<HttpRequestMessage> CreateAuthenticatedRequestAsync(HttpMethod method, string path, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var apiKey = configuration["Resend:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException("Resend API key is not configured.");
        }

        var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        return Task.FromResult(request);
    }

}
