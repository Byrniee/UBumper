using Microsoft.Extensions.DependencyInjection;
using UBumper.Domain.Preferences;
using UBumper.Domain.Updates;
using UBumper.Persistence.Files;
using UBumper.Persistence.Preferences;
using UBumper.Persistence.Updates;

namespace UBumper.Persistence;

/// <summary>
/// Registers the persistence services with the dependency injection container.
/// </summary>
public static class PersistenceServiceCollectionExtensions
{
    /// <summary>
    /// Adds the persistence services: <see cref="IPreferencesStore"/> and <see cref="IUpdateStateStore"/>, kept as
    /// JSON files in the per-user app-data folder.
    /// </summary>
    /// <param name="services">The service collection to add to.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddPersistence(this IServiceCollection services)
    {
        services.AddSingleton<IAppDataDirectory>(_ => AppDataDirectory.ForCurrentUser());

        // Singletons: each store serialises its own reads and writes.
        services.AddSingleton<IPreferencesStore, JsonPreferencesStore>();
        services.AddSingleton<IUpdateStateStore, JsonUpdateStateStore>();

        return services;
    }
}
