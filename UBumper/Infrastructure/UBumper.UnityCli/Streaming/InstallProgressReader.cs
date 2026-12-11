using UBumper.Domain.Editors;
using UBumper.UnityCli.Json;
using UBumper.UnityCli.Mapping;

namespace UBumper.UnityCli.Streaming;

/// <summary>
/// Turns one install's progress frames into progress reports. Recorded with CLI 1.3.0 (see
/// <c>docs/cli-notes.md</c>): download frames count 0 to 100, install frames hold <c>pct</c> at 83, a
/// <c>Queued...</c> download frame at 100 comes between each item's installer, and the last frame has no phase.
/// </summary>
internal sealed class InstallProgressReader
{
    private bool _installing;

    /// <summary>
    /// Reads one progress frame.
    /// </summary>
    /// <param name="frame">A frame whose type is <c>progress</c>.</param>
    /// <returns>The report to pass on, or <see langword="null"/> to drop the frame.</returns>
    public InstallProgress? Read(NdjsonFrameDto frame)
    {
        ArgumentNullException.ThrowIfNull(frame);

        InstallProgress progress = frame.MapToInstallProgress();
        bool finished = frame.Pct is double pct && pct >= 100;
        switch (progress.Phase)
        {
            case InstallPhase.Installing:
                _installing = true;
                return progress;
            case InstallPhase.Downloading when _installing && finished:
                // "Queued..." between two installers: the install is still running, not downloading again.
                return null;
            case InstallPhase.Starting when finished:
                // "Install complete".
                return new InstallProgress(InstallPhase.Installing, 100, progress.Message);
            default:
                return progress;
        }
    }
}
