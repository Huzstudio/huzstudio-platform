using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Huzstudio.AspNetCore;

/// <summary>Explicit host registration for JSON-only Minimal API applications.</summary>
public static class HuzstudioApiExtensions
{
    /// <summary>
    /// Adds a safe, first-priority Problem Details writer and makes binding errors catchable.
    /// Does not register authentication, controllers, validation generators, or telemetry exporters.
    /// </summary>
    public static IServiceCollection AddHuzstudioApi(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        if (services.Any(service => service.ImplementationType == typeof(SafeProblemDetailsWriter)))
        {
            throw new InvalidOperationException("Huzstudio API services are already registered.");
        }

        services.Insert(0, ServiceDescriptor.Singleton<IProblemDetailsWriter, SafeProblemDetailsWriter>());
        services.AddProblemDetails();
        services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);
        return services;
    }

    /// <summary>
    /// Adds trace and error handling before routing, authentication, authorization, and endpoints.
    /// Do not combine with developer exception pages or another error/status page middleware.
    /// </summary>
    public static IApplicationBuilder UseHuzstudioApi(this IApplicationBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        if (!app.ApplicationServices.GetServices<IProblemDetailsWriter>().Any(writer => writer is SafeProblemDetailsWriter))
        {
            throw new InvalidOperationException("Register AddHuzstudioApi before adding the middleware.");
        }
        if (app.Properties.ContainsKey(ApiPipelineState.ErrorBoundary))
        {
            throw new InvalidOperationException("Huzstudio API middleware is already registered.");
        }
        app.Properties[ApiPipelineState.ErrorBoundary] = true;
        return app.UseMiddleware<HuzstudioApiMiddleware>();
    }
}
