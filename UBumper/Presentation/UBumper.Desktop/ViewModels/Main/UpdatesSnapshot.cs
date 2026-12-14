using UBumper.Abstractions.Updates.CheckForAppRelease;
using UBumper.Abstractions.Updates.CheckForUpdates;

namespace UBumper.Desktop.ViewModels.Main;

/// <summary>
/// What the tray knows after a check, passed to the main window.
/// </summary>
/// <param name="Updates">The patch updates waiting.</param>
/// <param name="MinorReleases">The minor releases announced and not yet acknowledged.</param>
/// <param name="StatusText">The tray's status line, such as <c>Up to date (checked 14:02)</c>.</param>
/// <param name="IsChecking">Whether a check is running.</param>
/// <param name="CheckedAt">When the last check finished, or <see langword="null"/> before the first.</param>
internal sealed record UpdatesSnapshot(
    IReadOnlyList<PatchUpdate> Updates,
    IReadOnlyList<MinorReleaseNotice> MinorReleases,
    string StatusText,
    bool IsChecking,
    DateTimeOffset? CheckedAt)
{
    /// <summary>
    /// Gets the snapshot before the first check.
    /// </summary>
    public static UpdatesSnapshot Empty { get; } = new([], [], "Waiting for the first check…", false, null);

    /// <summary>
    /// Gets the newer U-Bumper to offer, if any.
    /// </summary>
    public AvailableAppRelease? AppRelease { get; init; }
}
