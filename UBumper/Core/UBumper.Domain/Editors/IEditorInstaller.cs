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
    /// <param name="acceptLicences">
    /// Whether to accept the licence terms of modules that have them. Pass <see langword="true"/> only after the user
    /// has accepted them; otherwise such an install fails with <see cref="ErrorKind.LicenceAcceptanceRequired"/>.
    /// </param>
    /// <param name="progress">Receives progress reports, if given.</param>
    /// <param name="cancellationToken">Cancels the install and stops the CLI.</param>
    /// <returns>Success, or the failure.</returns>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    Task<OperationResult> InstallLatestPatchAsync(
        EditorVersion installedVersion,
        bool acceptLicences,
        IProgress<InstallProgress>? progress,
        CancellationToken cancellationToken);

    /// <summary>
    /// Installs one editor version with no extra modules, for a release line that has no editor installed yet.
    /// </summary>
    /// <param name="version">The editor version to install.</param>
    /// <param name="acceptLicences">Whether to accept the licence terms of modules that have them; see <see cref="InstallLatestPatchAsync"/>.</param>
    /// <param name="progress">Receives progress reports, if given.</param>
    /// <param name="cancellationToken">Cancels the install and stops the CLI.</param>
    /// <returns>Success, or the failure.</returns>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    Task<OperationResult> InstallAsync(
        EditorVersion version,
        bool acceptLicences,
        IProgress<InstallProgress>? progress,
        CancellationToken cancellationToken);

    /// <summary>
    /// Uninstalls an editor. The caller must first make sure no registered project still uses it.
    /// </summary>
    /// <param name="version">The editor to remove.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>Success, or the failure (<see cref="ErrorKind.NotFound"/> when it is not installed).</returns>
    Task<OperationResult> UninstallAsync(EditorVersion version, CancellationToken cancellationToken);
}
