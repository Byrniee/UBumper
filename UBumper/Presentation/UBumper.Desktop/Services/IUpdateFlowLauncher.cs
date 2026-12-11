using UBumper.Abstractions.Updates.CheckForUpdates;

namespace UBumper.Desktop.Services;

/// <summary>
/// Starts the install-and-move flow for a patch update.
/// </summary>
internal interface IUpdateFlowLauncher
{
    /// <summary>
    /// Starts the flow for an update. Called on the UI thread.
    /// </summary>
    /// <param name="update">The update to install.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>A task that completes once the flow has been started.</returns>
    Task LaunchAsync(PatchUpdate update, CancellationToken cancellationToken);
}
