using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using UBumper.Abstractions.Cli.CheckCliAvailable;
using UBumper.Abstractions.Editors.InstallPatch;
using UBumper.Abstractions.Editors.RemoveUnusedEditor;
using UBumper.Abstractions.Handlers;
using UBumper.Abstractions.Preferences.GetPreferences;
using UBumper.Abstractions.Preferences.UpdatePreferences;
using UBumper.Abstractions.Projects.FindOpenProjects;
using UBumper.Abstractions.Projects.UpgradeProjects;
using UBumper.Abstractions.Updates.CheckForUpdates;
using UBumper.Abstractions.Updates.MarkMinorReleaseNotified;
using UBumper.Abstractions.Updates.SkipVersion;
using UBumper.Abstractions.Updates.SnoozeUpdate;
using UBumper.Application.Cli.CheckCliAvailable;
using UBumper.Application.Editors.InstallPatch;
using UBumper.Application.Editors.RemoveUnusedEditor;
using UBumper.Application.Preferences.GetPreferences;
using UBumper.Application.Preferences.UpdatePreferences;
using UBumper.Application.Projects.FindOpenProjects;
using UBumper.Application.Projects.UpgradeProjects;
using UBumper.Application.Releases;
using UBumper.Application.Updates.CheckForUpdates;
using UBumper.Application.Updates.MarkMinorReleaseNotified;
using UBumper.Application.Updates.SkipVersion;
using UBumper.Application.Updates.SnoozeUpdate;

namespace UBumper.Application;

/// <summary>
/// Registers the application services with the dependency injection container.
/// </summary>
public static class ApplicationServiceCollectionExtensions
{
    /// <summary>
    /// Adds the application services: one <see cref="IRequestHandler{TRequest, TResponse}"/> per use case, their
    /// validators, a release-list reader that keeps the list for 12 hours, and <see cref="TimeProvider.System"/> unless a <see cref="TimeProvider"/> is registered already.
    /// </summary>
    /// <param name="services">The service collection to add to.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Validators hold no state, and the handlers that use them are held by singletons (the background checks
        // and the tray), so they are singletons too rather than FluentValidation's default of scoped.
        services.AddValidatorsFromAssembly(typeof(ApplicationServiceCollectionExtensions).Assembly, ServiceLifetime.Singleton, includeInternalTypes: true);
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<ReleaseListReader>();
        services.AddSingleton<IReleaseListReader, CachingReleaseListReader>();

        services.AddTransient<IRequestHandler<CheckForUpdatesRequest, CheckForUpdatesResponse>, CheckForUpdatesHandler>();
        services.AddTransient<IRequestHandler<SnoozeUpdateRequest, SnoozeUpdateResponse>, SnoozeUpdateHandler>();
        services.AddTransient<IRequestHandler<SkipVersionRequest, SkipVersionResponse>, SkipVersionHandler>();
        services.AddTransient<IRequestHandler<MarkMinorReleaseNotifiedRequest, MarkMinorReleaseNotifiedResponse>, MarkMinorReleaseNotifiedHandler>();
        services.AddTransient<IRequestHandler<CheckCliAvailableRequest, CheckCliAvailableResponse>, CheckCliAvailableHandler>();
        services.AddTransient<IRequestHandler<GetPreferencesRequest, GetPreferencesResponse>, GetPreferencesHandler>();
        services.AddTransient<IRequestHandler<UpdatePreferencesRequest, UpdatePreferencesResponse>, UpdatePreferencesHandler>();
        services.AddTransient<IRequestHandler<InstallPatchRequest, InstallPatchResponse>, InstallPatchHandler>();
        services.AddTransient<IRequestHandler<FindOpenProjectsRequest, FindOpenProjectsResponse>, FindOpenProjectsHandler>();
        services.AddTransient<IRequestHandler<UpgradeProjectsRequest, UpgradeProjectsResponse>, UpgradeProjectsHandler>();
        services.AddTransient<IRequestHandler<RemoveUnusedEditorRequest, RemoveUnusedEditorResponse>, RemoveUnusedEditorHandler>();

        return services;
    }
}
