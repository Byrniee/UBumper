using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Moq;
using UBumper.Abstractions.Cli.CheckCliAvailable;
using UBumper.Abstractions.Handlers;
using UBumper.Abstractions.Preferences.GetPreferences;
using UBumper.Abstractions.Updates.CheckForAppRelease;
using UBumper.Abstractions.Updates.CheckForUpdates;
using UBumper.Domain.Preferences;
using UBumper.Domain.Results;
using UBumper.Scheduling.Updates;

namespace UBumper.Scheduling.Tests.TestSupport;

/// <summary>
/// A scheduler wired to mocked handlers, a fake clock and a recording observer.
/// </summary>
internal sealed class SchedulerHarness : IDisposable
{
    public static readonly DateTimeOffset Start = new(2026, 12, 11, 9, 0, 0, TimeSpan.Zero);

    private readonly CancellationTokenSource _stop = new();

    public SchedulerHarness()
    {
        CheckCli
            .Setup(handler => handler.HandleAsync(It.IsAny<CheckCliAvailableRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<CheckCliAvailableResponse>.Success(new CheckCliAvailableResponse(CliAvailability.Available, new Version(1, 3, 0), new Version(1, 3))));
        CheckForUpdates
            .Setup(handler => handler.HandleAsync(It.IsAny<CheckForUpdatesRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<CheckForUpdatesResponse>.Success(EmptyResponse));
        CheckForAppRelease
            .Setup(handler => handler.HandleAsync(It.IsAny<CheckForAppReleaseRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<CheckForAppReleaseResponse>.Success(new CheckForAppReleaseResponse(null, false)));
        GetPreferences
            .Setup(handler => handler.HandleAsync(It.IsAny<GetPreferencesRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => OperationResult<GetPreferencesResponse>.Success(new GetPreferencesResponse(UserPreferences.Default with { PollInterval = PollInterval })));
        Scheduler = new UpdateCheckScheduler(
            CheckCli.Object,
            CheckForUpdates.Object,
            CheckForAppRelease.Object,
            GetPreferences.Object,
            Observer,
            Signal,
            Time,
            NullLogger<UpdateCheckScheduler>.Instance);
    }

    public static CheckForUpdatesResponse EmptyResponse { get; } = new([], [], [], []);

    public FakeTimeProvider Time { get; } = new(Start);

    public RecordingObserver Observer { get; } = new();

    public Mock<IRequestHandler<CheckCliAvailableRequest, CheckCliAvailableResponse>> CheckCli { get; } = new();

    public Mock<IRequestHandler<CheckForUpdatesRequest, CheckForUpdatesResponse>> CheckForUpdates { get; } = new();

    public Mock<IRequestHandler<CheckForAppReleaseRequest, CheckForAppReleaseResponse>> CheckForAppRelease { get; } = new();

    public Mock<IRequestHandler<GetPreferencesRequest, GetPreferencesResponse>> GetPreferences { get; } = new();

    public TimeSpan PollInterval { get; set; } = TimeSpan.FromHours(6);

    public UpdateCheckSignal Signal { get; } = new();

    public UpdateCheckScheduler Scheduler { get; }

    public Task Running { get; private set; } = Task.CompletedTask;

    public void StartScheduler()
    {
        Running = Scheduler.RunAsync(_stop.Token);
    }

    public Task StopAsync()
    {
        _stop.Cancel();
        return Running.WaitAsync(TimeSpan.FromSeconds(10));
    }

    /// <summary>
    /// Moves past the start-up delay and waits for the first check to finish and the next one to be scheduled.
    /// </summary>
    public async Task<ObservedEvent> RunFirstCheckAsync()
    {
        StartScheduler();
        Time.Advance(UpdateCheckScheduler.StartupDelay);
        await Observer.NextAsync(ObservedEventKind.Started);
        await Observer.NextAsync(ObservedEventKind.Completed);
        return await Observer.NextAsync(ObservedEventKind.Scheduled);
    }

    public void VerifyChecks(int count)
    {
        CheckForUpdates.Verify(handler => handler.HandleAsync(It.IsAny<CheckForUpdatesRequest>(), It.IsAny<CancellationToken>()), Times.Exactly(count));
    }

    public void Dispose()
    {
        _stop.Cancel();
        _stop.Dispose();
        Signal.Dispose();
    }
}
