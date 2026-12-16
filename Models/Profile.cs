namespace PortfolioApp.Models;

public sealed class Profile
{
    public string Name { get; set; } = "";
    public string Title { get; set; } = "";
    public string Summary { get; set; } = "";
    public string Location { get; set; } = "";
    public bool Available { get; set; }
    public string PortraitUrl { get; set; } = "images/ibrahim.jpg";
    public string GithubUrl { get; set; } = "";
    public string LinkedInUrl { get; set; } = "";
    public string WhatsAppUrl { get; set; } = "";
    public string WhatsAppNumber { get; set; } = "";
    public string ApiBaseUrl { get; set; } = "https://ibrahimtarek-api.runasp.net";
    public string Email { get; set; } = "";
    public string Phone { get; set; } = "";
    public string SecondaryPhone { get; set; } = "";
    public string ResumeUrl { get; set; } = "";
    public string FormspreeEndpoint { get; set; } = "";
    public string BookingUrl { get; set; } = "";
    public string BookingDuration { get; set; } = "";
    public string BookingFormat { get; set; } = "";
    public string NewsletterProvider { get; set; } = "";
    public string NewsletterReachFormId { get; set; } = "";
    public string NewsletterFormEndpoint { get; set; } = "";
    public string AnalyticsProvider { get; set; } = "";
    public string AnalyticsSiteId { get; set; } = "";
}
