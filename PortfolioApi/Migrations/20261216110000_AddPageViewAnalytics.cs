using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PortfolioApi.Migrations
{
    /// <inheritdoc />
    public partial class AddPageViewAnalytics : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_SiteContentDocuments",
                table: "SiteContentDocuments");

            migrationBuilder.AlterColumn<string>(
                name: "Key",
                table: "SiteContentDocuments",
                type: "nvarchar(120)",
                maxLength: 120,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            migrationBuilder.AddPrimaryKey(
                name: "PK_SiteContentDocuments",
                table: "SiteContentDocuments",
                column: "Key");

            migrationBuilder.CreateTable(
                name: "PageViewDailies",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Route = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    DateUtc = table.Column<DateOnly>(type: "date", nullable: false),
                    Views = table.Column<int>(type: "int", nullable: false, defaultValue: 0)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PageViewDailies", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PageViewDailies_DateUtc",
                table: "PageViewDailies",
                column: "DateUtc");

            migrationBuilder.CreateIndex(
                name: "IX_PageViewDailies_Route_DateUtc",
                table: "PageViewDailies",
                columns: new[] { "Route", "DateUtc" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PageViewDailies");

            migrationBuilder.DropPrimaryKey(
                name: "PK_SiteContentDocuments",
                table: "SiteContentDocuments");

            migrationBuilder.AlterColumn<string>(
                name: "Key",
                table: "SiteContentDocuments",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(120)",
                oldMaxLength: 120);

            migrationBuilder.AddPrimaryKey(
                name: "PK_SiteContentDocuments",
                table: "SiteContentDocuments",
                column: "Key");
        }
    }
}
