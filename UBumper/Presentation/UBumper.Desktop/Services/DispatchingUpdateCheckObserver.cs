using Avalonia.Threading;
using UBumper.Abstractions.Cli.CheckCliAvailable;
using UBumper.Abstractions.Updates.CheckForAppRelease;
using UBumper.Abstractions.Updates.CheckForUpdates;
using UBumper.Abstractions.Updates.Monitoring;
using UBumper.Desktop.ViewModels;
using UBumper.Domain.Results;

namespace UBumper.Desktop.Services;

/// <summary>
/// Passes the background checks' reports to the <see cref="TrayViewModel"/> on the UI thread.
/// </summary>
internal sealed class DispatchingUpdateCheckObserver : IUpdateCheckObserver
{
    private readonly TrayViewModel _tray;

    /// <summary>
    /// Initializes a new instance of the <see cref="DispatchingUpdateCheckObserver"/> class.
    /// </summary>
    /// <param name="tray">The tray view model.</param>
    public DispatchingUpdateCheckObserver(TrayViewModel tray)
    {
        _tray = tray;
    }

    /// <inheritdoc />
    public void CheckStarted()
    {
        Dispatcher.UIThread.Post(_tray.CheckStarted);
    }

    /// <inheritdoc />
    public void CheckCompleted(CheckForUpdatesResponse response, DateTimeOffset checkedAt)
    {
        Dispatcher.UIThread.Post(() => _tray.CheckCompleted(response, checkedAt));
    }

    /// <inheritdoc />
    public void CheckFailed(OperationError error, DateTimeOffset failedAt)
    {
        Dispatcher.UIThread.Post(() => _tray.CheckFailed(error, failedAt));
    }

    /// <inheritdoc />
    public void CliUnavailable(CheckCliAvailableResponse availability)
    {
        Dispatcher.UIThread.Post(() => _tray.CliUnavailable(availability));
    }

    /// <inheritdoc />
    public void NextCheckScheduled(DateTimeOffset dueAt)
    {
        Dispatcher.UIThread.Post(() => _tray.NextCheckScheduled(dueAt));
    }

    /// <inheritdoc />
    public void AppReleaseChecked(CheckForAppReleaseResponse response)
    {
        Dispatcher.UIThread.Post(() => _tray.AppReleaseChecked(response));
    }
}
