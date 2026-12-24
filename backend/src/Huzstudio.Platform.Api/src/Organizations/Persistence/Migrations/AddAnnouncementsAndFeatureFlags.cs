using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Huzstudio.Platform.Api.Organizations.Persistence.Migrations;

/// <summary>Product maintenance announcements and feature flags.</summary>
[DbContext(typeof(OrganizationsDbContext))]
[Migration("20261026172000_AddAnnouncementsAndFeatureFlags")]
public sealed class AddAnnouncementsAndFeatureFlags : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Announcements",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedBy = table.Column<string>(type: "character varying(36)", maxLength: 36, nullable: false),
                EndsAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Message = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                Product = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                Severity = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                StartsAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Version = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Announcements", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Announcements_EndsAt_StartsAt",
            table: "Announcements",
            columns: new[] { "EndsAt", "StartsAt" });

        migrationBuilder.CreateTable(
            name: "FeatureFlags",
            columns: table => new
            {
                Key = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                Description = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                Enabled = table.Column<bool>(type: "boolean", nullable: false),
                Organizations = table.Column<string>(type: "character varying(8192)", maxLength: 8192, nullable: false),
                Percentage = table.Column<int>(type: "integer", nullable: false),
                Products = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                UpdatedBy = table.Column<string>(type: "character varying(36)", maxLength: 36, nullable: false),
                Version = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_FeatureFlags", x => x.Key);
            });
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "Announcements");
        migrationBuilder.DropTable(name: "FeatureFlags");
    }
}
