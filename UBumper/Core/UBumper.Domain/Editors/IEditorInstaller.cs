using UBumper.Domain.Results;
using UBumper.Domain.Versions;

namespace UBumper.Domain.Editors;

/// <summary>
/// Installs and removes Unity editors.
/// </summary>
public interface IEditorInstaller
{
    /// <summary>
    /// Installs the newest patch in the release line of an installed editor, carrying its modules over.
    /// The installed editor is kept.
    /// </summary>
    /// <param name="installedVersion">The installed editor to upgrade from.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>Success, or the failure.</returns>
    Task<OperationResult> InstallLatestPatchAsync(EditorVersion installedVersion, CancellationToken cancellationToken);

    /// <summary>
    /// Uninstalls an editor. The caller must first make sure no registered project still uses it.
    /// </summary>
    /// <param name="version">The editor to remove.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>Success, or the failure (<see cref="ErrorKind.NotFound"/> when it is not installed).</returns>
    Task<OperationResult> UninstallAsync(EditorVersion version, CancellationToken cancellationToken);
}
