using UBumper.Domain.Versions;

namespace UBumper.Abstractions.Projects.UpgradeProjects;

/// <summary>
/// Asks to move projects, one at a time, to an installed patch release. Cancelling stops between projects:
/// a project that has started is finished first.
/// </summary>
/// <param name="Target">The installed patch release to move the projects to.</param>
/// <param name="Projects">The projects, in the order to move them.</param>
/// <param name="Progress">Receives each project's state as it changes, if given.</param>
public sealed record UpgradeProjectsRequest(
    EditorVersion Target,
    IReadOnlyList<ProjectUpgradeItem> Projects,
    IProgress<ProjectUpgradeOutcome>? Progress);
