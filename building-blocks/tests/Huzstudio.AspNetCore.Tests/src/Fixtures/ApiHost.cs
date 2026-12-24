using Huzstudio.AspNetCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Huzstudio.AspNetCore.Tests;

internal sealed class ApiHost : IAsyncDisposable
{
    internal const string Secret = "private-input-sentinel";
    private readonly WebApplication app;
    public HttpClient Client { get; }
    public List<string> Logs { get; private set; } = [];
    public int? StartedFailureStatus { get; private set; }

    private ApiHost(WebApplication app)
    {
        this.app = app;
        Client = app.GetTestClient();
    }

    public static async Task<ApiHost> StartAsync()
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = Environments.Development
        });
        builder.WebHost.UseTestServer();
        List<string> logs = [];
        builder.Logging.ClearProviders();
        builder.Logging.AddProvider(new CaptureLoggerProvider(logs));
        builder.Services.AddHuzstudioApi();
        builder.Services.AddValidation();
        builder.Services.AddAuthentication("Test").AddScheme<AuthenticationSchemeOptions, TestAuthentication>("Test", _ => { });
        builder.Services.AddAuthorization(options => options.AddPolicy("admin", policy => policy.RequireRole("admin")));
        WebApplication app = builder.Build();
        ApiHost? fixture = null;
        app.Use(async (context, next) =>
        {
            try
            {
                await next(context);
            }
            catch when (context.Request.Path == "/started")
            {
                fixture!.StartedFailureStatus = context.Response.HasStarted ? context.Response.StatusCode : -1;
                throw;
            }
        });
        app.UseHuzstudioApi();
        app.UseRouting();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapMethods("/ok", ["GET", "HEAD"], () => HuzstudioApiResults.Json(new { state = "ready" }));
        app.MapMethods("/throw", ["GET", "HEAD"], (HttpContext _) => Throw());
        app.MapGet("/no-content", () => Results.NoContent());
        app.MapGet("/status/{status:int}", (int status) => Results.StatusCode(status));
        app.MapPost("/json", (JsonPayload payload) => HuzstudioApiResults.Json(payload));
        app.MapPost("/auto-validation", (ValidationPayload payload) => HuzstudioApiResults.Json(payload));
        app.MapGet("/validation", () => HuzstudioApiResults.Validation(new ApiValidationFailure("name", ApiValidationRule.Required)));
        app.MapGet("/native-validation", () => Results.ValidationProblem(new Dictionary<string, string[]> { [Secret] = [Secret] }));
        app.MapGet("/native-problem", () => Results.Problem(detail: Secret, instance: Secret, statusCode: 409,
            extensions: new Dictionary<string, object?> { ["token"] = Secret }));
        app.MapGet("/admin-only", () => HuzstudioApiResults.Json(new { state = "ready" })).RequireAuthorization("admin");
        app.MapGet("/rate-limit", (HttpContext context) =>
        {
            context.Response.Headers.RetryAfter = "30";
            return HuzstudioApiResults.Problem(429);
        });
        app.MapGet("/started", async (HttpContext context) =>
        {
            await context.Response.WriteAsync("partial");
            await context.Response.Body.FlushAsync();
            throw new InvalidOperationException(Secret);
        });
        await app.StartAsync();
        fixture = new ApiHost(app);
        fixture.Logs = logs;
        return fixture;
    }

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await app.DisposeAsync();
    }

    private static IResult Throw() => throw new InvalidOperationException(Secret);
}
