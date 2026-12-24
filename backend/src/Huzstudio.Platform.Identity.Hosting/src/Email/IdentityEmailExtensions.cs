using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Huzstudio.Platform.Identity.Hosting;

public static class IdentityEmailExtensions
{
    public static IServiceCollection AddResendIdentityEmail(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(ResendEmailOptions.Create(configuration));
        services.AddHttpClient("Huzstudio.Resend", client => { client.Timeout = TimeSpan.FromSeconds(3); client.MaxResponseContentBufferSize = 16384; })
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false, UseCookies = false, ConnectTimeout = TimeSpan.FromSeconds(1), MaxConnectionsPerServer = 2 });
        services.AddSingleton<ResendEmailSender>(); return services;
    }
}
