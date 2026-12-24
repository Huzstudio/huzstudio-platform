using Microsoft.EntityFrameworkCore;

namespace Huzstudio.Platform.Identity.AdminApi;

internal static class AdminSecurityLock
{
    internal static Task AcquireAsync(AdminIdentityDbContext database, CancellationToken token) =>
        database.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({719946281L})", token);
}
