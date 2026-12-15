using System.Net;

namespace PortfolioApi.Services;

public static class EmailTemplateRenderer
{
    private const string PageBackground = "#f3f7f5";
    private const string Teal = "#183f3d";
    private const string Orange = "#e96f2a";

    public static string LeadNotification(string leadType, string name, string email, string phone, string details)
    {
        var safeType = WebUtility.HtmlEncode(leadType);
        var safeName = WebUtility.HtmlEncode(name);
        var safeEmail = WebUtility.HtmlEncode(email);
        var safePhone = WebUtility.HtmlEncode(phone);
        var safeDetails = WebUtility.HtmlEncode(details).Replace("\r\n", "\n").Replace("\n", "<br>");

        return Layout($"""
            <p style="margin:0 0 20px;color:#526261">A new {safeType} arrived through your portfolio.</p>
            <table role="presentation" style="width:100%;border-collapse:collapse;color:#263534">
              <tr><td style="padding:8px 0;font-weight:700">Name</td><td style="padding:8px 0">{safeName}</td></tr>
              <tr><td style="padding:8px 0;font-weight:700">Email</td><td style="padding:8px 0"><a href="mailto:{safeEmail}" style="color:{Teal}">{safeEmail}</a></td></tr>
              <tr><td style="padding:8px 0;font-weight:700">Phone</td><td style="padding:8px 0">{safePhone}</td></tr>
            </table>
            <div style="margin-top:18px;padding:18px;background:{PageBackground};border-radius:10px;color:#263534">{safeDetails}</div>
            """);
    }

    public static string Campaign(string subject, string content, string? unsubscribeUrl, bool isTest = false)
    {
        var safeSubject = WebUtility.HtmlEncode(subject);
        var safeContent = WebUtility.HtmlEncode(content).Replace("\r\n", "\n").Replace("\n", "<br>");
        var footer = isTest
            ? "<p style=\"margin:30px 0 0;padding-top:18px;border-top:1px solid #dbe7e3;color:#72807d;font-size:12px\">This preview was sent only to contact@ibrahimtarek.dev.</p>"
            : $"<p style=\"margin:30px 0 0;padding-top:18px;border-top:1px solid #dbe7e3;color:#72807d;font-size:12px\">You are receiving this because you subscribed to Ibrahim Tarek's newsletter.<br><a href=\"{WebUtility.HtmlEncode(unsubscribeUrl)}\" style=\"color:{Teal}\">Unsubscribe from newsletter</a></p>";

        return Layout($"""
            <h1 style="margin:0 0 20px;color:{Teal};font-size:26px;line-height:1.25">{safeSubject}</h1>
            <div style="color:#354644;font-size:16px;line-height:1.8">{safeContent}</div>
            {footer}
            """);
    }

    private static string Layout(string body) => $$"""
        <!doctype html>
        <html lang="en">
          <head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Ibrahim Tarek</title></head>
          <body style="margin:0;padding:28px 12px;background:{{PageBackground}};font-family:Arial,Helvetica,sans-serif;color:#182d2c">
            <table role="presentation" style="width:100%;max-width:640px;margin:0 auto;border-spacing:0">
              <tr><td style="padding:8px 8px 18px;color:{{Teal}};font-size:18px;font-weight:700;letter-spacing:.02em">Ibrahim Tarek</td></tr>
              <tr><td style="padding:32px;background:#fff;border:1px solid #dbe7e3;border-radius:14px;box-shadow:0 12px 36px rgba(18,45,44,.08)">{{body}}</td></tr>
              <tr><td style="padding:18px 8px;text-align:center;color:#72807d;font-size:12px">ASP.NET Core · C# · Backend Engineering<br><a href="https://ibrahimtarek.dev" style="color:{{Teal}}">ibrahimtarek.dev</a></td></tr>
            </table>
          </body>
        </html>
        """;
}
