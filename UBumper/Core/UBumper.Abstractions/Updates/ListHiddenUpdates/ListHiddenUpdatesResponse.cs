using UBumper.Domain.Versions;

namespace UBumper.Abstractions.Updates.ListHiddenUpdates;

/// <summary>
/// The patch releases the user has skipped or snoozed.
/// </summary>
/// <param name="SkippedVersions">The skipped versions, newest first.</param>
/// <param name="Snoozes">The snoozes still running: timed ones, soonest to end first, then those waiting for a project to be opened. Ended snoozes are left out.</param>
public sealed record ListHiddenUpdatesResponse(IReadOnlyList<EditorVersion> SkippedVersions, IReadOnlyList<SnoozedUpdate> Snoozes)
{
    /// <summary>
    /// Gets the folders of the projects pinned to their editor, sorted.
    /// </summary>
    public IReadOnlyList<string> PinnedProjects { get; init; } = [];
}
