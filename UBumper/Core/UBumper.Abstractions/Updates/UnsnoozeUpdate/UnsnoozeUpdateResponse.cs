using UBumper.Domain.Versions;

namespace UBumper.Abstractions.Updates.UnsnoozeUpdate;

/// <summary>
/// The version whose snooze ended.
/// </summary>
/// <param name="Version">The version no longer snoozed.</param>
/// <param name="CheckStarted">Whether a check was started; <see langword="false"/> when one was already running.</param>
public sealed record UnsnoozeUpdateResponse(EditorVersion Version, bool CheckStarted);
