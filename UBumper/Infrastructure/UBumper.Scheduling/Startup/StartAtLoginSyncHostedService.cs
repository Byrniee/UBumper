using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using UBumper.Abstractions.Handlers;
using UBumper.Abstractions.Startup.SyncStartAtLogin;
using UBumper.Domain.Results;

namespace UBumper.Scheduling.Startup;

/// <summary>
/// Makes the start-at-login entry match the saved setting when U-Bumper starts. A failure is logged and does not
/// stop U-Bumper.
/// </summary>
internal sealed class StartAtLoginSyncHostedService : IHostedService
{
    private readonly IRequestHandler<SyncStartAtLoginRequest, SyncStartAtLoginResponse> _sync;
    private readonly ILogger<StartAtLoginSyncHostedService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="StartAtLoginSyncHostedService"/> class.
    /// </summary>
    /// <param name="sync">Syncs the entry.</param>
    /// <param name="logger">The logger.</param>
    public StartAtLoginSyncHostedService(
        IRequestHandler<SyncStartAtLoginRequest, SyncStartAtLoginResponse> sync,
        ILogger<StartAtLoginSyncHostedService> logger)
    {
        _sync = sync;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        OperationResult<SyncStartAtLoginResponse> result = await _sync
            .HandleAsync(new SyncStartAtLoginRequest(), cancellationToken)
            .ConfigureAwait(false);
        if (!result.IsSuccess)
        {
            _logger.LogWarning("Could not sync the start-at-login entry: {Message}", result.Error.Message);
        }
        else if (result.Value.Changed)
        {
            _logger.LogInformation("Start-at-login entry synced: start at login is {State}", result.Value.StartAtLogin ? "on" : "off");
        }
    }

    /// <inheritdoc />
    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}
