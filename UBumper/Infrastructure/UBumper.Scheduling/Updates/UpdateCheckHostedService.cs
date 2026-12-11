using Microsoft.Extensions.Hosting;

namespace UBumper.Scheduling.Updates;

/// <summary>
/// Runs the <see cref="UpdateCheckScheduler"/> for as long as the host runs.
/// </summary>
internal sealed class UpdateCheckHostedService : BackgroundService
{
    private readonly UpdateCheckScheduler _scheduler;

    /// <summary>
    /// Initializes a new instance of the <see cref="UpdateCheckHostedService"/> class.
    /// </summary>
    /// <param name="scheduler">The scheduler to run.</param>
    public UpdateCheckHostedService(UpdateCheckScheduler scheduler)
    {
        _scheduler = scheduler;
    }

    /// <inheritdoc />
    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        return _scheduler.RunAsync(stoppingToken);
    }
}
