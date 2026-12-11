using Microsoft.Extensions.DependencyInjection;
using UBumper.Abstractions.Platform;
using UBumper.Platform.Browser;

namespace UBumper.Platform;

/// <summary>
/// Registers the platform integration services with the dependency injection container.
/// </summary>
public static class PlatformServiceCollectionExtensions
{
    /// <summary>
    /// Adds the platform integration services: <see cref="IUrlLauncher"/>.
    /// </summary>
    /// <param name="services">The service collection to add to.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddPlatform(this IServiceCollection services)
    {
        services.AddSingleton<IUrlLauncher, SystemUrlLauncher>();
        return services;
    }
}
