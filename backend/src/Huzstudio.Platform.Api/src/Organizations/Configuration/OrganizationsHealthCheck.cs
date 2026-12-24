using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Huzstudio.Platform.Api;

internal sealed class OrganizationsHealthCheck(IServiceScopeFactory scopes) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope(); var database = scope.ServiceProvider.GetRequiredService<OrganizationsDbContext>();
            return await database.Database.CanConnectAsync(cancellationToken) && !(await database.Database.GetPendingMigrationsAsync(cancellationToken)).Any() ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy();
        }
        catch (Exception) { return HealthCheckResult.Unhealthy(); }
    }
}
