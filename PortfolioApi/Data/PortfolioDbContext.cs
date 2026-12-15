using Microsoft.EntityFrameworkCore;
using PortfolioApi.Models;

namespace PortfolioApi.Data;

public class PortfolioDbContext(DbContextOptions<PortfolioDbContext> options) : DbContext(options)
{
    public DbSet<ContactMessage> ContactMessages => Set<ContactMessage>();
    public DbSet<CourseWaitlistEntry> CourseWaitlistEntries => Set<CourseWaitlistEntry>();
    public DbSet<NewsletterSubscriber> NewsletterSubscribers => Set<NewsletterSubscriber>();
    public DbSet<MaintenanceInquiry> MaintenanceInquiries => Set<MaintenanceInquiry>();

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

        modelBuilder.Entity<MaintenanceInquiry>(entity =>
        {
            entity.ToTable("MaintenanceInquiries");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Plan).IsRequired().HasMaxLength(20);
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
