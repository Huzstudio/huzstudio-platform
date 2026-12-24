using Microsoft.EntityFrameworkCore;
using Huzstudio.Platform.Api;
using Huzstudio.Platform.Hosting;

if (args is ["--health-probe"])
{
    return await HealthProbeClient.RunAsync();
}

bool importingLocations = args is ["--import-locations", _];
bool migration = args is ["--migrate"] || importingLocations;
var builder = WebApplication.CreateBuilder(migration ? [] : args);
builder.AddPlatformFoundation();
bool organizations = builder.AddOrganizations(migration);
await using var app = builder.Build();
if (importingLocations)
{
    await using var scope = app.Services.CreateAsyncScope();
    try { return await LocationImport.RunAsync(scope.ServiceProvider.GetRequiredService<OrganizationsDbContext>(), args[1]); }
    catch (Exception error) when (error is IOException or System.Text.Json.JsonException or InvalidOperationException or FormatException or OverflowException or Npgsql.NpgsqlException or OperationCanceledException)
    { Console.Error.WriteLine("Location import failed; existing committed snapshot retained. Private diagnostics suppressed."); return 1; }
}
if (migration)
{
    await using var scope = app.Services.CreateAsyncScope();
    using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(30));
    await scope.ServiceProvider.GetRequiredService<OrganizationsDbContext>().Database.MigrateAsync(deadline.Token);
    Console.WriteLine("Organization migrations applied."); return 0;
}
app.UsePlatformFoundation();
if (organizations) { app.MapOrganizations(); app.MapLocations(); }
await app.RunAsync();
return 0;
