using System.Net;
using System.Text.Json;
using Huzstudio.AspNetCore;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Huzstudio.AspNetCore.Tests;

internal sealed class ProtectedApiHost(WebApplication app) : IAsyncDisposable
{
    internal WebApplication App => app;
    internal HttpClient Client { get; } = app.GetTestClient();
    internal TaskCompletionSource Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    internal TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    internal static async Task<ProtectedApiHost> StartAsync(ApiProtectionOptions? options = null,
        bool https = true, IPAddress? remote = null)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Testing" });
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();
        builder.Services.AddHuzstudioApi();
        builder.AddHuzstudioApiProtection(options ?? new ApiProtectionOptions { AllowedHosts = ["api.test"] });
        WebApplication app = builder.Build();
        ProtectedApiHost? fixture = null;
        app.UseHuzstudioApi();
        app.Use(async (context, next) =>
        {
            context.Connection.RemoteIpAddress = remote ?? IPAddress.Parse("198.51.100.10");
            await next(context);
        });
        app.UseHuzstudioApiProtection();
        app.UseRouting();
        app.UseHuzstudioApiLimits();
        app.MapGet("/ping", () => HuzstudioApiResults.Json(new { state = "ready" }));
        app.MapPost("/body", async (HttpContext context) =>
        {
            await context.Request.Body.CopyToAsync(Stream.Null, context.RequestAborted);
            return Results.NoContent();
        });
        app.MapPost("/json", (JsonElement value) => HuzstudioApiResults.Json(value));
        app.MapGet("/wait", async (HttpContext context) =>
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, context.RequestAborted);
            return Results.NoContent();
        });
        app.MapGet("/hold", async (HttpContext context) =>
        {
            fixture!.Entered.TrySetResult();
            await fixture.Release.Task.WaitAsync(context.RequestAborted);
            return Results.NoContent();
        });
        app.MapGet("/throw", (HttpContext _) => Throw());
        await app.StartAsync();
        fixture = new ProtectedApiHost(app);
        fixture.Client.BaseAddress = new Uri((https ? "https" : "http") + "://api.test");
        return fixture;
    }

    private static IResult Throw() => throw new InvalidOperationException("Synthetic failure.");

    public async ValueTask DisposeAsync()
    {
        Release.TrySetResult();
        Client.Dispose();
        await app.DisposeAsync();
    }
}
