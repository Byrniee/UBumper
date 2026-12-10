using Microsoft.Extensions.DependencyInjection;

namespace UBumper.Platform;

/// <summary>
/// Registers the platform integration services with the dependency injection container.
/// </summary>
public static class PlatformServiceCollectionExtensions
{
    /// <summary>
    /// Adds the platform integration services.
    /// </summary>
    /// <param name="services">The service collection to add to.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddPlatform(this IServiceCollection services)
    {
        return services;
    }
}
