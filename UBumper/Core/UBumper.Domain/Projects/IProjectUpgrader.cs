using UBumper.Domain.Results;
using UBumper.Domain.Versions;

namespace UBumper.Domain.Projects;

/// <summary>
/// Performs a full upgrade of a project: opens it headless in the target editor so the editor
/// upgrades it, then waits for the editor to quit.
/// </summary>
public interface IProjectUpgrader
{
    /// <summary>
    /// Upgrades one project to an installed editor version.
    /// </summary>
    /// <param name="projectPath">The full path of the project folder.</param>
    /// <param name="targetVersion">The installed editor version to move the project to.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>Success, or the failure.</returns>
    Task<OperationResult> UpgradeAsync(string projectPath, EditorVersion targetVersion, CancellationToken cancellationToken);
}
