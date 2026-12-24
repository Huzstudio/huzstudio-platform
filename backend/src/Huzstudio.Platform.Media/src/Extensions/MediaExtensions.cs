using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Huzstudio.Platform.Media;

public static class MediaExtensions
{
    public static IServiceCollection AddPlatformMedia(this IServiceCollection services, IConfiguration configuration, bool development)
    {
        services.AddSingleton<ImageProcessor>();
        string mode = configuration["Media:Mode"] ?? "Disabled";
        if (mode == "Disabled") { services.AddSingleton<IImageStore, UnavailableImageStore>(); }
        else if (mode == "Test" && development) { services.AddSingleton<IImageStore, TestImageStore>(); }
        else if (mode == "R2")
        {
            services.AddSingleton(R2StorageOptions.Create(configuration)); services.AddSingleton<IImageStore, R2ImageStore>();
        }
        else { throw new InvalidOperationException("An explicit supported media storage mode is required."); }
        return services;
    }
}
