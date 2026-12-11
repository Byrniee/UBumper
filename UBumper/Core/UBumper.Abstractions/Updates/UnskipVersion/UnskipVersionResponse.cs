using UBumper.Domain.Versions;

namespace UBumper.Abstractions.Updates.UnskipVersion;

/// <summary>
/// The version offered again.
/// </summary>
/// <param name="Version">The version no longer skipped.</param>
/// <param name="CheckStarted">Whether a check was started; <see langword="false"/> when one was already running.</param>
public sealed record UnskipVersionResponse(EditorVersion Version, bool CheckStarted);
