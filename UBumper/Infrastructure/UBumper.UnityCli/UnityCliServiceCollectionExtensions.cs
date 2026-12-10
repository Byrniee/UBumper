using Microsoft.Extensions.DependencyInjection;

namespace UBumper.UnityCli;

/// <summary>
/// Registers the Unity CLI gateway services with the dependency injection container.
/// </summary>
public static class UnityCliServiceCollectionExtensions
{
    /// <summary>
    /// Adds the Unity CLI gateway services.
    /// </summary>
    /// <param name="services">The service collection to add to.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddUnityCli(this IServiceCollection services)
    {
        return services;
    }
}
