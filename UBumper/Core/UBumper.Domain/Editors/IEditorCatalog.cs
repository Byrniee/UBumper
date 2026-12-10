using UBumper.Domain.Releases;
using UBumper.Domain.Results;
using UBumper.Domain.Versions;

namespace UBumper.Domain.Editors;

/// <summary>
/// Reads which Unity editors are installed and which releases exist.
/// </summary>
public interface IEditorCatalog
{
    /// <summary>
    /// Lists the editors installed on this machine.
    /// </summary>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>The installed editors, or the failure.</returns>
    Task<OperationResult<IReadOnlyList<InstalledEditor>>> GetInstalledEditorsAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Lists, for each installed editor, the newest patch in its release line.
    /// </summary>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>One entry per installed editor, or the failure.</returns>
    Task<OperationResult<IReadOnlyList<PatchUpgrade>>> GetAvailableUpgradesAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Gets the details of one release, including its changeset.
    /// </summary>
    /// <param name="version">The release version.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>The release details, or the failure (<see cref="ErrorKind.NotFound"/> when no such release exists).</returns>
    Task<OperationResult<ReleaseInfo>> GetReleaseInfoAsync(EditorVersion version, CancellationToken cancellationToken);

    /// <summary>
    /// Lists releases available for download, newest first.
    /// </summary>
    /// <param name="query">Which page to fetch.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>The page of releases, or the failure.</returns>
    Task<OperationResult<ReleasePage>> GetReleasesAsync(ReleaseQuery query, CancellationToken cancellationToken);
}
