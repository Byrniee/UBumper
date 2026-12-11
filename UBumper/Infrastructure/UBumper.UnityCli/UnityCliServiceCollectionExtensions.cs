using Microsoft.Extensions.DependencyInjection;
using UBumper.Domain.Cli;
using UBumper.Domain.Editors;
using UBumper.Domain.Projects;
using UBumper.UnityCli.Cli;
using UBumper.UnityCli.Editors;
using UBumper.UnityCli.Process;
using UBumper.UnityCli.Projects;

namespace UBumper.UnityCli;

/// <summary>
/// Registers the Unity CLI gateway services with the dependency injection container.
/// </summary>
public static class UnityCliServiceCollectionExtensions
{
    /// <summary>
    /// Adds the Unity CLI gateway services: <see cref="IUnityCliVersionReader"/>, <see cref="IEditorCatalog"/>,
    /// <see cref="IEditorInstaller"/>, <see cref="IProjectRegistry"/>, <see cref="IProjectUpgrader"/> and <see cref="IProjectVersionFile"/>.
    /// </summary>
    /// <param name="services">The service collection to add to.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddUnityCli(this IServiceCollection services)
    {
        services.AddSingleton<IUnityExecutableLocator>(_ => new UnityExecutableLocator());
        services.AddSingleton<ICliRunner, ProcessCliRunner>();
        services.AddSingleton<UnityCliClient>();

        services.AddSingleton<IUnityCliVersionReader, UnityCliVersionReader>();
        services.AddSingleton<IEditorCatalog, UnityEditorCatalog>();
        services.AddSingleton<IEditorInstaller, UnityEditorInstaller>();
        services.AddSingleton<IProjectRegistry, UnityProjectRegistry>();
        services.AddSingleton<IProjectUpgrader, UnityProjectUpgrader>();
        services.AddSingleton<IProjectVersionFile, ProjectVersionFile>();

        return services;
    }
}
