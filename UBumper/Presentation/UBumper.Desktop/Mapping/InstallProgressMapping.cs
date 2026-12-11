using UBumper.Domain.Editors;

namespace UBumper.Desktop.Mapping;

/// <summary>
/// Maps <see cref="InstallProgress"/> to what the Install page shows.
/// </summary>
internal static class InstallProgressMapping
{
    /// <summary>
    /// Maps a progress report to the status line.
    /// </summary>
    /// <param name="progress">The report.</param>
    /// <returns>The status line.</returns>
    public static string MapToStatusText(this InstallProgress progress)
    {
        ArgumentNullException.ThrowIfNull(progress);

        return progress.Phase switch
        {
            InstallPhase.Downloading when progress.Percent is int percent => $"{progress.Message ?? "Downloading"} ({percent}%)",
            InstallPhase.Downloading => progress.Message ?? "Downloading…",
            InstallPhase.Installing when progress.Percent == 100 => progress.Message ?? "Install complete",
            InstallPhase.Installing => $"{progress.Message ?? "Installing…"} This step shows no progress and can take a few minutes.",
            _ => progress.Message ?? "Starting the install…",
        };
    }
}
