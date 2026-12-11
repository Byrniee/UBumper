using UBumper.Domain.Editors;
using UBumper.UnityCli.Json;

namespace UBumper.UnityCli.Mapping;

/// <summary>
/// Maps NDJSON progress frames to <see cref="InstallProgress"/>.
/// </summary>
internal static class NdjsonFrameDtoMapping
{
    /// <summary>
    /// Maps a progress frame. The CLI holds <c>pct</c> at 50 for the whole install phase because the installers
    /// report nothing, so that phase has no percentage.
    /// </summary>
    /// <param name="frame">A frame whose type is <c>progress</c>.</param>
    /// <returns>The progress report.</returns>
    public static InstallProgress MapToInstallProgress(this NdjsonFrameDto frame)
    {
        ArgumentNullException.ThrowIfNull(frame);

        InstallPhase phase = frame.Phase switch
        {
            "download" => InstallPhase.Downloading,
            "install" => InstallPhase.Installing,
            _ => InstallPhase.Starting,
        };

        int? percent = phase == InstallPhase.Downloading && frame.Pct is double pct
            ? (int)Math.Clamp(Math.Round(pct), 0, 100)
            : null;
        string? message = string.IsNullOrWhiteSpace(frame.Msg) ? null : frame.Msg.Trim();
        return new InstallProgress(phase, percent, message);
    }
}
