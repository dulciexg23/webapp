using Microsoft.Extensions.DependencyInjection;

namespace AudioTourApp;

public static class ServiceHelper
{
    public static T GetRequiredService<T>() where T : notnull
    {
        var services = IPlatformApplication.Current?.Services;
        if (services is null)
            throw new InvalidOperationException("Service provider is not available.");

        return services.GetRequiredService<T>();
    }
}
