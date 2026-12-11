using UBumper.Domain.Projects;
using UBumper.Domain.Releases;
using UBumper.Domain.Versions;

namespace UBumper.Abstractions.Updates.CheckForUpdates;

/// <summary>
/// A newer final patch release for a release line that registered projects use.
/// </summary>
/// <param name="Line">The release line, such as <c>6000.3</c>.</param>
/// <param name="Target">The newest final patch in the line.</param>
/// <param name="Release">The target's release details, including its changeset.</param>
/// <param name="Projects">The projects in the line on an older version than <paramref name="Target"/>.</param>
/// <param name="IsTargetInstalled">Whether the target editor is installed already.</param>
public sealed record PatchUpdate(
    ReleaseLine Line,
    EditorVersion Target,
    ReleaseInfo Release,
    IReadOnlyList<UnityProject> Projects,
    bool IsTargetInstalled)
{
    /// <summary>
    /// Gets the projects on this line, behind the target, that are pinned to their editor and so are not offered it.
    /// </summary>
    public IReadOnlyList<UnityProject> PinnedProjects { get; init; } = [];
}
