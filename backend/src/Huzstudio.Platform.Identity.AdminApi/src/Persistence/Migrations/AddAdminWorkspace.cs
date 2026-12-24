using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Huzstudio.Platform.Identity.AdminApi.Persistence.Migrations;

/// <summary>Operator workspace: dual control, tickets, notifications, saved views, deployments, alert/dunning state and step-up sessions.</summary>
[DbContext(typeof(AdminIdentityDbContext))]
[Migration("20261026170000_AddAdminWorkspace")]
public sealed class AddAdminWorkspace : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "ElevatedUntil",
            table: "Sessions",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "AlertStates",
            columns: table => new
            {
                Key = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                ChangedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                NotifiedAt = table.Column<DateTimeOffset?>(type: "timestamp with time zone", nullable: true),
                State = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AlertStates", x => x.Key);
            });

        migrationBuilder.CreateTable(
            name: "Approvals",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                DecidedAt = table.Column<DateTimeOffset?>(type: "timestamp with time zone", nullable: true),
                DecidedBy = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                DecisionNote = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                ExpiresAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Kind = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                RequestedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                RequestedBy = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                ResultCode = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                Status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                Summary = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                TargetId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                TargetType = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                Version = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Approvals", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Approvals_Kind_TargetId",
            table: "Approvals",
            columns: new[] { "Kind", "TargetId" },
            unique: true,
            filter: "\"Status\" = 'pending'");

        migrationBuilder.CreateIndex(
            name: "IX_Approvals_RequestedAt_Id",
            table: "Approvals",
            columns: new[] { "RequestedAt", "Id" });

        migrationBuilder.CreateIndex(
            name: "IX_Approvals_Status_RequestedAt",
            table: "Approvals",
            columns: new[] { "Status", "RequestedAt" });

        migrationBuilder.CreateTable(
            name: "Deployments",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Actor = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                Detail = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                Environment = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                FinishedAt = table.Column<DateTimeOffset?>(type: "timestamp with time zone", nullable: true),
                Revision = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                Service = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                StartedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Deployments", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Deployments_Service_StartedAt",
            table: "Deployments",
            columns: new[] { "Service", "StartedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_Deployments_StartedAt_Id",
            table: "Deployments",
            columns: new[] { "StartedAt", "Id" });

        migrationBuilder.CreateTable(
            name: "DunningRecords",
            columns: table => new
            {
                OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                Count = table.Column<int>(type: "integer", nullable: false),
                LastSentAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_DunningRecords", x => x.OrganizationId);
            });

        migrationBuilder.CreateIndex(
            name: "IX_DunningRecords_LastSentAt",
            table: "DunningRecords",
            column: "LastSentAt");

        migrationBuilder.CreateTable(
            name: "Notifications",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Kind = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                Link = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                ReadAt = table.Column<DateTimeOffset?>(type: "timestamp with time zone", nullable: true),
                Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                UserId = table.Column<string>(type: "text", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Notifications", x => x.Id);
                table.ForeignKey(
                    name: "FK_Notifications_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Notifications_CreatedAt",
            table: "Notifications",
            column: "CreatedAt");

        migrationBuilder.CreateIndex(
            name: "IX_Notifications_UserId_CreatedAt",
            table: "Notifications",
            columns: new[] { "UserId", "CreatedAt" });

        migrationBuilder.CreateTable(
            name: "SavedViews",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Name = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                Query = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                Screen = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                UserId = table.Column<string>(type: "text", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SavedViews", x => x.Id);
                table.ForeignKey(
                    name: "FK_SavedViews_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_SavedViews_UserId_Screen",
            table: "SavedViews",
            columns: new[] { "UserId", "Screen" });

        migrationBuilder.CreateTable(
            name: "Settings",
            columns: table => new
            {
                Key = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                UpdatedBy = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                Value = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                Version = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Settings", x => x.Key);
            });

        migrationBuilder.CreateTable(
            name: "Tickets",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                AssigneeId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedBy = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                DueAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Priority = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                Status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                Subject = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                TargetId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                TargetType = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Version = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Tickets", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Tickets_AssigneeId",
            table: "Tickets",
            column: "AssigneeId");

        migrationBuilder.CreateIndex(
            name: "IX_Tickets_Status_DueAt",
            table: "Tickets",
            columns: new[] { "Status", "DueAt" });

        migrationBuilder.CreateIndex(
            name: "IX_Tickets_TargetType_TargetId",
            table: "Tickets",
            columns: new[] { "TargetType", "TargetId" });

        migrationBuilder.CreateIndex(
            name: "IX_Tickets_UpdatedAt_Id",
            table: "Tickets",
            columns: new[] { "UpdatedAt", "Id" });

        migrationBuilder.CreateTable(
            name: "TicketComments",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                AuthorId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                Body = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                TicketId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_TicketComments", x => x.Id);
                table.ForeignKey(
                    name: "FK_TicketComments_Tickets_TicketId",
                    column: x => x.TicketId,
                    principalTable: "Tickets",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_TicketComments_TicketId_CreatedAt",
            table: "TicketComments",
            columns: new[] { "TicketId", "CreatedAt" });

        migrationBuilder.CreateTable(
            name: "Preferences",
            columns: table => new
            {
                UserId = table.Column<string>(type: "text", nullable: false),
                Key = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Value = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Preferences", x => new { x.UserId, x.Key });
                table.ForeignKey(
                    name: "FK_Preferences_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "AlertStates");
        migrationBuilder.DropTable(name: "Approvals");
        migrationBuilder.DropTable(name: "Deployments");
        migrationBuilder.DropTable(name: "DunningRecords");
        migrationBuilder.DropTable(name: "Notifications");
        migrationBuilder.DropTable(name: "SavedViews");
        migrationBuilder.DropTable(name: "Settings");
        migrationBuilder.DropTable(name: "TicketComments");
        migrationBuilder.DropTable(name: "Preferences");
        migrationBuilder.DropTable(name: "Tickets");
        migrationBuilder.DropColumn(name: "ElevatedUntil", table: "Sessions");
    }
}
