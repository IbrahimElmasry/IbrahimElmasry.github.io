using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using PortfolioApi.Data;

#nullable disable

namespace PortfolioApi.Migrations;

[DbContext(typeof(PortfolioDbContext))]
[Migration("20261215153000_AddNewsletterCampaignManagement")]
public sealed partial class AddNewsletterCampaignManagement : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "NewsletterCampaignDrafts",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Subject = table.Column<string>(type: "nvarchar(180)", maxLength: 180, nullable: false),
                Content = table.Column<string>(type: "nvarchar(max)", maxLength: 10000, nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                TestSentAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                BroadcastSentAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table => table.PrimaryKey("PK_NewsletterCampaignDrafts", x => x.Id));

        migrationBuilder.CreateTable(
            name: "NewsletterCampaignSends",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                CampaignId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                DraftId = table.Column<int>(type: "int", nullable: false),
                Subject = table.Column<string>(type: "nvarchar(180)", maxLength: 180, nullable: false),
                SentAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                RecipientCount = table.Column<int>(type: "int", nullable: false),
                SuccessCount = table.Column<int>(type: "int", nullable: false),
                FailureCount = table.Column<int>(type: "int", nullable: false),
                Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_NewsletterCampaignSends", x => x.Id));

        migrationBuilder.CreateIndex(
            name: "IX_NewsletterCampaignDrafts_UpdatedAtUtc",
            table: "NewsletterCampaignDrafts",
            column: "UpdatedAtUtc");

        migrationBuilder.CreateIndex(
            name: "IX_NewsletterCampaignSends_CampaignId",
            table: "NewsletterCampaignSends",
            column: "CampaignId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_NewsletterCampaignSends_SentAtUtc",
            table: "NewsletterCampaignSends",
            column: "SentAtUtc");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "NewsletterCampaignDrafts");
        migrationBuilder.DropTable(name: "NewsletterCampaignSends");
    }
}
