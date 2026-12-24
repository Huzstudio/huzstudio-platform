using Huzstudio.AspNetCore;

// Local, loopback-only smoke host. This is not the production platform API.
WebApplicationBuilder builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    EnvironmentName = "Development"
});
builder.WebHost.UseUrls("http://127.0.0.1:0");
builder.Services.AddHuzstudioApi();
builder.AddHuzstudioApiProtection(new ApiProtectionOptions
{
    AllowedHosts = ["localhost", "127.0.0.1"],
    RequireHttps = false
});
await using WebApplication app = builder.Build();
app.UseHuzstudioApi();
app.UseHuzstudioApiProtection();
app.UseRouting();
app.UseHuzstudioApiLimits();
app.MapGet("/sample/v1/ping", () => HuzstudioApiResults.Json(new { state = "ready" }))
    .Produces(StatusCodes.Status200OK);
await app.StartAsync();
Console.WriteLine("HUZSTUDIO_SMOKE_ADDRESS=" + app.Urls.Single());
await app.WaitForShutdownAsync();
