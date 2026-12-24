using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Huzstudio.Platform.Identity.AdminApi.Persistence.Migrations;

[DbContext(typeof(AdminIdentityDbContext))]
[Migration("20261027120000_AddAuditFilterIndexes")]
public sealed class AddAuditFilterIndexes : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateIndex(name: "IX_Audit_Event_OccurredAt", table: "Audit", columns: new[] { "Event", "OccurredAt" });
        migrationBuilder.CreateIndex(name: "IX_Audit_TargetType_TargetId_OccurredAt", table: "Audit", columns: new[] { "TargetType", "TargetId", "OccurredAt" });
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(name: "IX_Audit_Event_OccurredAt", table: "Audit");
        migrationBuilder.DropIndex(name: "IX_Audit_TargetType_TargetId_OccurredAt", table: "Audit");
    }
}
