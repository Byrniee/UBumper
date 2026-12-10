using UBumper.Domain.Results;
using UBumper.Domain.Versions;

namespace UBumper.Domain.Projects;

/// <summary>
/// Reads and writes a project's <c>ProjectSettings/ProjectVersion.txt</c>, which is how a Quick move
/// changes a project's editor version.
/// </summary>
public interface IProjectVersionFile
{
    /// <summary>
    /// Reads the editor version a project records.
    /// </summary>
    /// <param name="projectPath">The full path of the project folder.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>The recorded version, or the failure (<see cref="ErrorKind.NotFound"/> when the file is missing).</returns>
    Task<OperationResult<ProjectVersion>> ReadAsync(string projectPath, CancellationToken cancellationToken);

    /// <summary>
    /// Records a new editor version in a project, keeping the file's other lines and line endings.
    /// </summary>
    /// <param name="projectPath">The full path of the project folder.</param>
    /// <param name="version">The new editor version.</param>
    /// <param name="changeset">The changeset of the new version, such as <c>22188f149405</c>.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>Success, or the failure.</returns>
    Task<OperationResult> WriteAsync(string projectPath, EditorVersion version, string changeset, CancellationToken cancellationToken);
}
