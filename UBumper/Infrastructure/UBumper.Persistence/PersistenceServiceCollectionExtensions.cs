using Microsoft.Extensions.DependencyInjection;
using UBumper.Abstractions.Platform;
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
    /// JSON files in the per-user app-data folder, <see cref="IDataFolder"/>, that folder, and <see cref="ISingleInstanceGuard"/>, a lock file in the same
    /// folder.
    /// </summary>
    /// <param name="services">The service collection to add to.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddPersistence(this IServiceCollection services)
    {
        services.AddSingleton(_ => AppDataDirectory.ForCurrentUser());
        services.AddSingleton<IAppDataDirectory>(provider => provider.GetRequiredService<AppDataDirectory>());
        services.AddSingleton<IDataFolder>(provider => provider.GetRequiredService<AppDataDirectory>());

        // Singletons: each store serialises its own reads and writes.
        services.AddSingleton<IPreferencesStore, JsonPreferencesStore>();
        services.AddSingleton<IUpdateStateStore, JsonUpdateStateStore>();
        services.AddSingleton<ISingleInstanceGuard, LockFileSingleInstanceGuard>();

        return services;
    }
}
