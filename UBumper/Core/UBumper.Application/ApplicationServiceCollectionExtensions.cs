using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using UBumper.Abstractions.Handlers;
using UBumper.Abstractions.Preferences.GetPreferences;
using UBumper.Abstractions.Preferences.UpdatePreferences;
using UBumper.Abstractions.Updates.CheckForUpdates;
using UBumper.Abstractions.Updates.MarkMinorReleaseNotified;
using UBumper.Abstractions.Updates.SkipVersion;
using UBumper.Abstractions.Updates.SnoozeUpdate;
using UBumper.Application.Preferences.GetPreferences;
using UBumper.Application.Preferences.UpdatePreferences;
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
    /// validators, and <see cref="TimeProvider.System"/> unless a <see cref="TimeProvider"/> is registered already.
    /// </summary>
    /// <param name="services">The service collection to add to.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(ApplicationServiceCollectionExtensions).Assembly, includeInternalTypes: true);
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<IReleaseListReader, ReleaseListReader>();

        services.AddTransient<IRequestHandler<CheckForUpdatesRequest, CheckForUpdatesResponse>, CheckForUpdatesHandler>();
        services.AddTransient<IRequestHandler<SnoozeUpdateRequest, SnoozeUpdateResponse>, SnoozeUpdateHandler>();
        services.AddTransient<IRequestHandler<SkipVersionRequest, SkipVersionResponse>, SkipVersionHandler>();
        services.AddTransient<IRequestHandler<MarkMinorReleaseNotifiedRequest, MarkMinorReleaseNotifiedResponse>, MarkMinorReleaseNotifiedHandler>();
        services.AddTransient<IRequestHandler<GetPreferencesRequest, GetPreferencesResponse>, GetPreferencesHandler>();
        services.AddTransient<IRequestHandler<UpdatePreferencesRequest, UpdatePreferencesResponse>, UpdatePreferencesHandler>();

        return services;
    }
}
