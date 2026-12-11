using UBumper.Domain.Projects;

namespace UBumper.Abstractions.Updates.CheckForUpdates;

/// <summary>
/// The result of an update check.
/// </summary>
/// <param name="Updates">One entry per release line with a newer final patch that some project is behind,
/// leaving out targets the user skipped or snoozed. Ordered by release line.</param>
/// <param name="MinorReleases">New minor releases not yet announced; empty when minor notices are turned off.</param>
/// <param name="Problems">Release lines, or the minor-release lookup, that could not be checked, and why.</param>
/// <param name="PreReleaseProjects">Projects on an alpha, beta or experimental editor, which U-Bumper does not
/// track.</param>
public sealed record CheckForUpdatesResponse(
    IReadOnlyList<PatchUpdate> Updates,
    IReadOnlyList<MinorReleaseNotice> MinorReleases,
    IReadOnlyList<UpdateCheckProblem> Problems,
    IReadOnlyList<UnityProject> PreReleaseProjects);
