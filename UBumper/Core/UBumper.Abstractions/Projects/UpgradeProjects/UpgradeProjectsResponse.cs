using UBumper.Domain.Versions;

namespace UBumper.Abstractions.Projects.UpgradeProjects;

/// <summary>
/// How each project fared.
/// </summary>
/// <param name="Target">The patch release the projects were moved to.</param>
/// <param name="Projects">One outcome per requested project, in request order.</param>
/// <param name="WasCancelled">Whether the run was cancelled before every project was tried.</param>
public sealed record UpgradeProjectsResponse(EditorVersion Target, IReadOnlyList<ProjectUpgradeOutcome> Projects, bool WasCancelled)
{
    /// <summary>
    /// Gets the versions the upgraded projects were moved off, oldest first, without repeats: the editors that may
    /// no longer be needed.
    /// </summary>
    public IReadOnlyList<EditorVersion> ReplacedVersions => Projects
        .Where(project => project.Status == ProjectUpgradeStatus.Upgraded && project.PreviousVersion is not null)
        .Select(project => project.PreviousVersion!)
        .Where(version => version != Target)
        .Distinct()
        .Order()
        .ToList();
}
