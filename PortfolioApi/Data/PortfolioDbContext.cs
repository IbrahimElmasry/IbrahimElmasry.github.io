using Microsoft.EntityFrameworkCore;
using PortfolioApi.Models;

namespace PortfolioApi.Data;

public class PortfolioDbContext(DbContextOptions<PortfolioDbContext> options) : DbContext(options)
{
    public DbSet<ContactMessage> ContactMessages => Set<ContactMessage>();
    public DbSet<CourseWaitlistEntry> CourseWaitlistEntries => Set<CourseWaitlistEntry>();
    public DbSet<NewsletterSubscriber> NewsletterSubscribers => Set<NewsletterSubscriber>();
    public DbSet<MaintenanceInquiry> MaintenanceInquiries => Set<MaintenanceInquiry>();
    public DbSet<NewsletterCampaignDraft> NewsletterCampaignDrafts => Set<NewsletterCampaignDraft>();
    public DbSet<NewsletterCampaignSend> NewsletterCampaignSends => Set<NewsletterCampaignSend>();
    public DbSet<SiteContentDocument> SiteContentDocuments => Set<SiteContentDocument>();
    public DbSet<PageViewDaily> PageViewDailies => Set<PageViewDaily>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ContactMessage>(entity =>
        {
            entity.ToTable("ContactMessages");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.FirstName).IsRequired().HasMaxLength(100);
            entity.Property(e => e.LastName).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Email).IsRequired().HasMaxLength(254);
            entity.Property(e => e.Phone).IsRequired().HasMaxLength(32);
            entity.Property(e => e.PreferredContactMethod).IsRequired().HasMaxLength(20);
            entity.Property(e => e.Message).IsRequired().HasMaxLength(4000);
            entity.Property(e => e.Status).IsRequired().HasMaxLength(20).HasDefaultValue(LeadStatuses.New);
            entity.Property(e => e.CreatedAtUtc).HasDefaultValueSql("GETUTCDATE()");
            entity.HasIndex(e => e.CreatedAtUtc);
            entity.HasIndex(e => e.Status);
        });

        modelBuilder.Entity<CourseWaitlistEntry>(entity =>
        {
            entity.ToTable("CourseWaitlistEntries");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.FirstName).IsRequired().HasMaxLength(100);
            entity.Property(e => e.LastName).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Email).IsRequired().HasMaxLength(254);
            entity.Property(e => e.Phone).IsRequired().HasMaxLength(32);
            entity.Property(e => e.CourseTopic).HasMaxLength(200);
            entity.Property(e => e.Status).IsRequired().HasMaxLength(20).HasDefaultValue(LeadStatuses.New);
            entity.Property(e => e.CreatedAtUtc).HasDefaultValueSql("GETUTCDATE()");
            entity.HasIndex(e => e.CreatedAtUtc);
            entity.HasIndex(e => e.Status);
        });

        modelBuilder.Entity<NewsletterSubscriber>(entity =>
        {
            entity.ToTable("NewsletterSubscribers");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Email).IsRequired().HasMaxLength(254);
            entity.Property(e => e.SubscribedAtUtc).HasDefaultValueSql("GETUTCDATE()");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.HasIndex(e => e.Email).IsUnique();
            entity.HasIndex(e => e.SubscribedAtUtc);
        });

        modelBuilder.Entity<NewsletterCampaignDraft>(entity =>
        {
            entity.ToTable("NewsletterCampaignDrafts");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Subject).IsRequired().HasMaxLength(180);
            entity.Property(e => e.Content).IsRequired().HasMaxLength(10000);
            entity.Property(e => e.CreatedAtUtc).HasDefaultValueSql("GETUTCDATE()");
            entity.Property(e => e.UpdatedAtUtc).HasDefaultValueSql("GETUTCDATE()");
            entity.HasIndex(e => e.UpdatedAtUtc);
        });

        modelBuilder.Entity<NewsletterCampaignSend>(entity =>
        {
            entity.ToTable("NewsletterCampaignSends");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Subject).IsRequired().HasMaxLength(180);
            entity.Property(e => e.Status).IsRequired().HasMaxLength(20);
            entity.Property(e => e.SentAtUtc).HasDefaultValueSql("GETUTCDATE()");
            entity.HasIndex(e => e.CampaignId).IsUnique();
            entity.HasIndex(e => e.SentAtUtc);
        });

        modelBuilder.Entity<SiteContentDocument>(entity =>
        {
            entity.ToTable("SiteContentDocuments");
            entity.HasKey(e => e.Key);
            entity.Property(e => e.Key).HasMaxLength(120);
            entity.Property(e => e.ContentType).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Content).IsRequired();
            entity.Property(e => e.UpdatedAtUtc).HasDefaultValueSql("GETUTCDATE()");
        });

        modelBuilder.Entity<PageViewDaily>(entity =>
        {
            entity.ToTable("PageViewDailies");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Route).IsRequired().HasMaxLength(200);
            entity.Property(e => e.DateUtc).IsRequired();
            entity.Property(e => e.Views).IsRequired().HasDefaultValue(0);
            entity.HasIndex(e => new { e.Route, e.DateUtc }).IsUnique();
            entity.HasIndex(e => e.DateUtc);
        });

        modelBuilder.Entity<MaintenanceInquiry>(entity =>
        {
            entity.ToTable("MaintenanceInquiries");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Plan).IsRequired().HasMaxLength(60);
            entity.Property(e => e.WebsiteUrl).HasMaxLength(500);
            entity.Property(e => e.Name).HasMaxLength(150);
            entity.Property(e => e.Phone).HasMaxLength(32);
            entity.Property(e => e.Email).HasMaxLength(254);
            entity.Property(e => e.Status).IsRequired().HasMaxLength(20).HasDefaultValue(LeadStatuses.New);
            entity.Property(e => e.CreatedAtUtc).HasDefaultValueSql("GETUTCDATE()");
            entity.HasIndex(e => e.CreatedAtUtc);
            entity.HasIndex(e => e.Status);
        });
    }
}
