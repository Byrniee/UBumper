using UBumper.Domain.Versions;

namespace UBumper.Abstractions.Updates.ListHiddenUpdates;

/// <summary>
/// A snoozed patch release.
/// </summary>
/// <param name="Version">The snoozed version.</param>
/// <param name="Until">When the snooze ends; <see langword="null"/> when it lasts until a project is opened.</param>
public sealed record SnoozedUpdate(EditorVersion Version, DateTimeOffset? Until);
