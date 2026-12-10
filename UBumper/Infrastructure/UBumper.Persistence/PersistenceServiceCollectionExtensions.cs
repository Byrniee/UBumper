using Microsoft.Extensions.DependencyInjection;

namespace UBumper.Persistence;

/// <summary>
/// Registers the persistence services with the dependency injection container.
/// </summary>
public static class PersistenceServiceCollectionExtensions
{
    /// <summary>
    /// Adds the persistence services.
    /// </summary>
    /// <param name="services">The service collection to add to.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddPersistence(this IServiceCollection services)
    {
        return services;
    }
}
