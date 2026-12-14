using Microsoft.Extensions.Logging;
using UBumper.Abstractions.Cli.CheckCliAvailable;
using UBumper.Abstractions.Handlers;
using UBumper.Abstractions.Preferences.GetPreferences;
using UBumper.Abstractions.Updates.CheckForAppRelease;
using UBumper.Abstractions.Updates.CheckForUpdates;
using UBumper.Abstractions.Updates.Monitoring;
using UBumper.Domain.Preferences;
using UBumper.Domain.Results;

namespace UBumper.Scheduling.Updates;

/// <summary>
/// Runs the update check <see cref="StartupDelay"/> after start, then every poll interval from the settings,
/// which are read again after every check. A new poll interval passed through <see cref="UpdateCheckSignal"/>
/// moves the next check at once: it becomes due one new interval after the last check, or now if that has passed. A check can also be asked for
/// at any time through <see cref="UpdateCheckSignal"/>; checks never overlap. Each check first makes sure the Unity CLI is usable, and reports to the
/// <see cref="IUpdateCheckObserver"/>.
/// </summary>
internal sealed class UpdateCheckScheduler
{
    /// <summary>
    /// How long after start the first check runs, so it does not slow down logging in.
    /// </summary>
    internal static readonly TimeSpan StartupDelay = TimeSpan.FromSeconds(5);

    private readonly IRequestHandler<CheckCliAvailableRequest, CheckCliAvailableResponse> _checkCli;
    private readonly IRequestHandler<CheckForUpdatesRequest, CheckForUpdatesResponse> _checkForUpdates;
    private readonly IRequestHandler<CheckForAppReleaseRequest, CheckForAppReleaseResponse> _checkForAppRelease;
    private readonly IRequestHandler<GetPreferencesRequest, GetPreferencesResponse> _getPreferences;
    private readonly IUpdateCheckObserver _observer;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<UpdateCheckScheduler> _logger;
    private readonly UpdateCheckSignal _signal;

    /// <summary>
    /// Initializes a new instance of the <see cref="UpdateCheckScheduler"/> class.
    /// </summary>
    /// <param name="checkCli">Checks that the Unity CLI is usable.</param>
    /// <param name="checkForUpdates">Runs the update check.</param>
    /// <param name="checkForAppRelease">Looks for a newer U-Bumper.</param>
    /// <param name="getPreferences">Reads the poll interval.</param>
    /// <param name="observer">Hears the results.</param>
    /// <param name="signal">Carries "check now" requests.</param>
    /// <param name="timeProvider">Gives the time and runs the waits.</param>
    /// <param name="logger">The logger.</param>
    public UpdateCheckScheduler(
        IRequestHandler<CheckCliAvailableRequest, CheckCliAvailableResponse> checkCli,
        IRequestHandler<CheckForUpdatesRequest, CheckForUpdatesResponse> checkForUpdates,
        IRequestHandler<CheckForAppReleaseRequest, CheckForAppReleaseResponse> checkForAppRelease,
        IRequestHandler<GetPreferencesRequest, GetPreferencesResponse> getPreferences,
        IUpdateCheckObserver observer,
        UpdateCheckSignal signal,
        TimeProvider timeProvider,
        ILogger<UpdateCheckScheduler> logger)
    {
        _checkCli = checkCli;
        _checkForUpdates = checkForUpdates;
        _checkForAppRelease = checkForAppRelease;
        _getPreferences = getPreferences;
        _observer = observer;
        _signal = signal;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <summary>
    /// Runs checks until <paramref name="cancellationToken"/> is cancelled.
    /// </summary>
    /// <param name="cancellationToken">Stops the checks; a running check is cancelled.</param>
    /// <returns>A task that completes once the checks have stopped.</returns>
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        try
        {
            await WaitAsync(StartupDelay, announce: false, cancellationToken).ConfigureAwait(false);
            while (!cancellationToken.IsCancellationRequested)
            {
                await CheckAsync(cancellationToken).ConfigureAwait(false);
                DateTimeOffset checkedAt = _timeProvider.GetUtcNow();
                bool rescheduled;
                do
                {
                    // The next check is due one interval after the last one; a new interval moves it.
                    TimeSpan interval = await ReadPollIntervalAsync(cancellationToken).ConfigureAwait(false);
                    TimeSpan delay = checkedAt + interval - _timeProvider.GetUtcNow();
                    rescheduled = await WaitAsync(delay > TimeSpan.Zero ? delay : TimeSpan.Zero, announce: true, cancellationToken).ConfigureAwait(false);
                }
                while (rescheduled);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Shutting down.
        }
        finally
        {
            _signal.Stop();
        }
    }

    private async Task CheckAsync(CancellationToken cancellationToken)
    {
        _signal.CheckStarting();

        // Runs beside the Unity check, and whether or not that one can run at all.
        Task<CheckForAppReleaseResponse?> appRelease = CheckAppReleaseAsync(cancellationToken);
        try
        {
            _observer.CheckStarted();
            OperationResult<CheckCliAvailableResponse> cli = await _checkCli
                .HandleAsync(new CheckCliAvailableRequest(), cancellationToken)
                .ConfigureAwait(false);
            if (!cli.IsSuccess)
            {
                Fail(cli.Error);
                return;
            }

            if (!cli.Value.IsAvailable)
            {
                _logger.LogWarning("Update check skipped: the Unity CLI is {Availability} (found {Version})", cli.Value.Availability, cli.Value.Version);
                _observer.CliUnavailable(cli.Value);
                return;
            }

            OperationResult<CheckForUpdatesResponse> result = await _checkForUpdates
                .HandleAsync(new CheckForUpdatesRequest(), cancellationToken)
                .ConfigureAwait(false);
            if (!result.IsSuccess)
            {
                Fail(result.Error);
                return;
            }

            _logger.LogInformation(
                "Update check found {Updates} updates, {Notices} minor notices and {Problems} problems",
                result.Value.Updates.Count,
                result.Value.MinorReleases.Count,
                result.Value.Problems.Count);
            _observer.CheckCompleted(result.Value, _timeProvider.GetUtcNow());
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            _logger.LogError(exception, "Update check failed unexpectedly");
            Fail(new OperationError(ErrorKind.Failed, exception.Message));
        }
        finally
        {
            CheckForAppReleaseResponse? release = await appRelease.ConfigureAwait(false);
            if (release is not null)
            {
                _observer.AppReleaseChecked(release);
            }

            _signal.CheckFinished();
        }
    }

    // A failure here is only logged: it never affects the Unity check or its messages.
    private async Task<CheckForAppReleaseResponse?> CheckAppReleaseAsync(CancellationToken cancellationToken)
    {
        try
        {
            OperationResult<CheckForAppReleaseResponse> result = await _checkForAppRelease
                .HandleAsync(new CheckForAppReleaseRequest(), cancellationToken)
                .ConfigureAwait(false);
            return result.IsSuccess ? result.Value : null;
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(exception, "Looking for a newer U-Bumper failed unexpectedly");
            return null;
        }
    }

    private void Fail(OperationError error)
    {
        _logger.LogWarning("Update check failed: {Kind} {Message}", error.Kind, error.Message);
        _observer.CheckFailed(error, _timeProvider.GetUtcNow());
    }

    private async Task<TimeSpan> ReadPollIntervalAsync(CancellationToken cancellationToken)
    {
        OperationResult<GetPreferencesResponse> preferences = await _getPreferences
            .HandleAsync(new GetPreferencesRequest(), cancellationToken)
            .ConfigureAwait(false);
        if (!preferences.IsSuccess)
        {
            _logger.LogWarning("Could not read the poll interval, using {Interval}: {Message}", UserPreferences.DefaultPollInterval, preferences.Error.Message);
            return UserPreferences.DefaultPollInterval;
        }

        TimeSpan interval = preferences.Value.Preferences.PollInterval;
        return UserPreferences.IsValidPollInterval(interval) ? interval : UserPreferences.DefaultPollInterval;
    }

    /// <summary>
    /// Waits for the delay to run out, a "check now" request or, when <paramref name="announce"/> is set, a new
    /// poll interval.
    /// </summary>
    /// <returns><see langword="true"/> when the poll interval changed, so the wait must be worked out again.</returns>
    private async Task<bool> WaitAsync(TimeSpan delay, bool announce, CancellationToken cancellationToken)
    {
        using CancellationTokenSource waitSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        Task timer = Task.Delay(delay, _timeProvider, waitSource.Token);
        Task requested = _signal.WaitAsync(waitSource.Token);
        Task rescheduled = announce ? _signal.WaitForRescheduleAsync(waitSource.Token) : Task.Delay(Timeout.Infinite, waitSource.Token);
        if (announce)
        {
            _observer.NextCheckScheduled(_timeProvider.GetUtcNow() + delay);
        }

        Task finished = await Task.WhenAny(timer, requested, rescheduled).ConfigureAwait(false);
        await waitSource.CancelAsync().ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
        return finished == rescheduled && finished.IsCompletedSuccessfully;
    }
}
