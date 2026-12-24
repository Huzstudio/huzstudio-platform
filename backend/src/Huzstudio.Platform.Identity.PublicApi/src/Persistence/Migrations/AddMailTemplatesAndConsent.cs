using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Huzstudio.Platform.Identity.PublicApi.Persistence.Migrations;

/// <summary>Mail templates, explicit marketing consent and message category.</summary>
[DbContext(typeof(PublicIdentityDbContext))]
[Migration("20261026171000_AddMailTemplatesAndConsent")]
public sealed class AddMailTemplatesAndConsent : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Category",
            table: "MailMessages",
            type: "character varying(16)",
            maxLength: 16,
            nullable: false,
            defaultValue: "operational");

        migrationBuilder.CreateTable(
            name: "MailPreferences",
            columns: table => new
            {
                UserId = table.Column<string>(type: "text", nullable: false),
                MarketingOptIn = table.Column<bool>(type: "boolean", nullable: false),
                Source = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_MailPreferences", x => x.UserId);
                table.ForeignKey(
                    name: "FK_MailPreferences_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_MailPreferences_MarketingOptIn",
            table: "MailPreferences",
            column: "MarketingOptIn");

        migrationBuilder.CreateTable(
            name: "MailTemplates",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Body = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: false),
                Category = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                Name = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                Subject = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                UpdatedBy = table.Column<string>(type: "character varying(36)", maxLength: 36, nullable: false),
                Version = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_MailTemplates", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_MailTemplates_Name",
            table: "MailTemplates",
            column: "Name",
            unique: true);
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "MailPreferences");
        migrationBuilder.DropTable(name: "MailTemplates");
        migrationBuilder.DropColumn(name: "Category", table: "MailMessages");
    }
}
