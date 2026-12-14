using UBumper.Domain.Results;

namespace UBumper.Domain.AppReleases;

/// <summary>
/// Reads U-Bumper's published releases.
/// </summary>
public interface IAppReleaseSource
{
    /// <summary>
    /// Gets the newest final release.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The release, or why it could not be read.</returns>
    Task<OperationResult<AppRelease>> GetLatestAsync(CancellationToken cancellationToken);
}
