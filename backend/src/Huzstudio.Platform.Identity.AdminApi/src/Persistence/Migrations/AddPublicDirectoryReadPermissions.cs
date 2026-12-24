using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Huzstudio.Platform.Identity.AdminApi.Persistence.Migrations;

[DbContext(typeof(AdminIdentityDbContext))]
[Migration("20261023194000_AddPublicDirectoryReadPermissions")]
public sealed class AddPublicDirectoryReadPermissions : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            INSERT INTO "AspNetRoleClaims" ("RoleId", "ClaimType", "ClaimValue")
            SELECT "Id", 'huzstudio.admin.permission', 'platform.users.read' FROM "AspNetRoles" AS role
            WHERE "Id" IN ('00000000-0000-0000-0000-000000000001', '00000000-0000-0000-0000-000000000002', '00000000-0000-0000-0000-000000000003')
            AND NOT EXISTS (SELECT 1 FROM "AspNetRoleClaims" AS claim WHERE claim."RoleId" = role."Id" AND claim."ClaimType" = 'huzstudio.admin.permission' AND claim."ClaimValue" = 'platform.users.read');
            UPDATE "Sessions" SET "RevokedAt" = CURRENT_TIMESTAMP WHERE "RevokedAt" IS NULL AND "UserId" IN
            (SELECT "UserId" FROM "AspNetUserRoles" WHERE "RoleId" IN ('00000000-0000-0000-0000-000000000001', '00000000-0000-0000-0000-000000000002', '00000000-0000-0000-0000-000000000003'));
            """);
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            DELETE FROM "AspNetRoleClaims" WHERE "ClaimType" = 'huzstudio.admin.permission' AND "ClaimValue" = 'platform.users.read'
            AND "RoleId" IN ('00000000-0000-0000-0000-000000000001', '00000000-0000-0000-0000-000000000002', '00000000-0000-0000-0000-000000000003');
            """);
    }
}
