using System.ComponentModel.DataAnnotations;

namespace PortfolioApi.DTOs;

public class CreateContactRequest
{
    [Required, StringLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string LastName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(254)]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(32)]
    public string Phone { get; set; } = string.Empty;

    [Required, RegularExpression("^(Email|WhatsApp)$", ErrorMessage = "PreferredContactMethod must be 'Email' or 'WhatsApp'.")]
    public string PreferredContactMethod { get; set; } = "WhatsApp";

    [Required, StringLength(4000, MinimumLength = 2)]
    public string Message { get; set; } = string.Empty;
}

public class CreateWaitlistRequest
{
    [Required, StringLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string LastName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(254)]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(32)]
    public string Phone { get; set; } = string.Empty;

    [StringLength(200)]
    public string? CourseTopic { get; set; }
}

public class CreateNewsletterRequest
{
    [Required, EmailAddress, StringLength(254)]
    public string Email { get; set; } = string.Empty;
}

public class CreateMaintenanceRequest
{
    [Required, StringLength(60), RegularExpression("^(Quarterly|Annual|DevCare Quarterly|DevCare Annual|DevCare Plus Quarterly|DevCare Plus Annual)$", ErrorMessage = "Plan must be Quarterly, Annual, DevCare Quarterly, DevCare Annual, DevCare Plus Quarterly, or DevCare Plus Annual.")]
    public string Plan { get; set; } = "DevCare Quarterly";

    [StringLength(500)]
    public string? WebsiteUrl { get; set; }

    [StringLength(150)]
    public string? Name { get; set; }

    [StringLength(32)]
    public string? Phone { get; set; }

    [EmailAddress, StringLength(254)]
    public string? Email { get; set; }
}

public class UpdateLeadStatusRequest
{
    [Required, StringLength(20)]
    public string Status { get; set; } = string.Empty;
}

public record AdminSummaryResponse(
    int ContactsTotal,
    int ContactsNew,
    int WaitlistTotal,
    int WaitlistNew,
    int NewsletterTotal,
    int NewsletterActive,
    int MaintenanceTotal,
    int MaintenanceNew,
    DateTime GeneratedAtUtc);
