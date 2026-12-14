using System.Threading.Channels;
using UBumper.Abstractions.Cli.CheckCliAvailable;
using UBumper.Abstractions.Updates.CheckForAppRelease;
using UBumper.Abstractions.Updates.CheckForUpdates;
using UBumper.Abstractions.Updates.Monitoring;
using UBumper.Domain.Results;

namespace UBumper.Scheduling.Tests.TestSupport;

/// <summary>
/// Records what the scheduler reports, in order, and lets a test wait for the next report.
/// </summary>
internal sealed class RecordingObserver : IUpdateCheckObserver
{
    private static readonly TimeSpan WaitTimeout = TimeSpan.FromSeconds(10);

    private readonly Channel<ObservedEvent> _events = Channel.CreateUnbounded<ObservedEvent>();

    public List<CheckForAppReleaseResponse> AppReleases { get; } = [];

    public void AppReleaseChecked(CheckForAppReleaseResponse response)
    {
        AppReleases.Add(response);
    }

    public void CheckStarted()
    {
        _events.Writer.TryWrite(new ObservedEvent(ObservedEventKind.Started, null));
    }

    public void CheckCompleted(CheckForUpdatesResponse response, DateTimeOffset checkedAt)
    {
        _events.Writer.TryWrite(new ObservedEvent(ObservedEventKind.Completed, checkedAt));
    }

    public void CheckFailed(OperationError error, DateTimeOffset failedAt)
    {
        _events.Writer.TryWrite(new ObservedEvent(ObservedEventKind.Failed, failedAt, error));
    }

    public void CliUnavailable(CheckCliAvailableResponse availability)
    {
        _events.Writer.TryWrite(new ObservedEvent(ObservedEventKind.CliUnavailable, null));
    }

    public void NextCheckScheduled(DateTimeOffset dueAt)
    {
        _events.Writer.TryWrite(new ObservedEvent(ObservedEventKind.Scheduled, dueAt));
    }

    /// <summary>
    /// Waits for the next report, which must be of the given kind.
    /// </summary>
    public async Task<ObservedEvent> NextAsync(ObservedEventKind expected)
    {
        using CancellationTokenSource timeout = new(WaitTimeout);
        ObservedEvent next = await _events.Reader.ReadAsync(timeout.Token);
        Assert.Equal(expected, next.Kind);
        return next;
    }

    /// <summary>
    /// Whether a report is waiting to be read.
    /// </summary>
    public bool HasPending()
    {
        return _events.Reader.TryPeek(out _);
    }
}
