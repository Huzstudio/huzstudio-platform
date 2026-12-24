using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Huzstudio.AspNetCore;

/// <summary>Shared, opt-in bot protection for browser form endpoints.</summary>
public static class TurnstileExtensions
{
    /// <summary>Registers bounded Siteverify validation; missing production configuration fails startup.</summary>
    public static IServiceCollection AddHuzstudioTurnstile(this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddSingleton(new TurnstileSettings(configuration, environment));
        services.AddScoped<TurnstileVerifier>();
        services.AddHttpClient("Huzstudio.Turnstile", client => client.Timeout = TimeSpan.FromSeconds(3))
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false, UseCookies = false, ConnectTimeout = TimeSpan.FromSeconds(1), MaxConnectionsPerServer = 8 });
        services.AddLogging(logging => logging.AddFilter("System.Net.Http.HttpClient.Huzstudio.Turnstile", LogLevel.None));
        return services;
    }
    /// <summary>Requires a fresh token bound to this fixed action and an explicitly allowed hostname.</summary>
    public static RouteHandlerBuilder RequireHuzstudioTurnstile(this RouteHandlerBuilder builder, string action)
    {
        if (string.IsNullOrWhiteSpace(action) || action.Length > 32 || action.Any(value => !char.IsAsciiLetterOrDigit(value) && value is not '_' and not '-'))
        { throw new ArgumentException("Use a fixed Turnstile action of at most 32 ASCII characters.", nameof(action)); }
        return builder.AddEndpointFilter(async (invocation, next) =>
        {
            int status = await invocation.HttpContext.RequestServices.GetRequiredService<TurnstileVerifier>().VerifyAsync(invocation.HttpContext, action);
            return status == 0 ? await next(invocation) : Results.Problem(statusCode: status);
        });
    }
    /// <summary>Returns only public widget configuration; never exposes the secret key.</summary>
    public static IResult HuzstudioTurnstileConfiguration(this IServiceProvider services)
    {
        var settings = services.GetRequiredService<TurnstileSettings>();
        return Results.Json(new { enabled = settings.Enabled, siteKey = settings.Enabled ? settings.SiteKey : null });
    }
}
