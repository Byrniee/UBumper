using Microsoft.Extensions.DependencyInjection;
using UBumper.Abstractions.Updates.Monitoring;
using UBumper.Scheduling.Startup;
using UBumper.Scheduling.Updates;

namespace UBumper.Scheduling;

/// <summary>
/// Registers the background services with the dependency injection container.
/// </summary>
public static class SchedulingServiceCollectionExtensions
{
    /// <summary>
    /// Adds the background update checks as a hosted service, <see cref="IUpdateCheckTrigger"/> to ask for one
    /// now, <see cref="IUpdateScheduleNotifier"/> to pass on a new poll interval, and a hosted service that syncs
    /// the start-at-login entry with the settings at start. The host must register an
    /// <see cref="IUpdateCheckObserver"/> to hear the results.
    /// </summary>
    /// <param name="services">The service collection to add to.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddScheduling(this IServiceCollection services)
    {
        services.AddSingleton<UpdateCheckSignal>();
        services.AddSingleton<IUpdateCheckTrigger>(provider => provider.GetRequiredService<UpdateCheckSignal>());
        services.AddSingleton<IUpdateScheduleNotifier>(provider => provider.GetRequiredService<UpdateCheckSignal>());
        services.AddSingleton<UpdateCheckScheduler>();
        services.AddHostedService<StartAtLoginSyncHostedService>();
        services.AddHostedService<UpdateCheckHostedService>();
        return services;
    }
}
