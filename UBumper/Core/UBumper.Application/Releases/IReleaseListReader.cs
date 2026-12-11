using UBumper.Domain.Releases;
using UBumper.Domain.Results;

namespace UBumper.Application.Releases;

/// <summary>
/// Reads Unity's whole release list, page by page.
/// </summary>
internal interface IReleaseListReader
{
    /// <summary>
    /// Reads every page of the release list.
    /// </summary>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>All releases, newest first, or the failure of the first page that could not be read.</returns>
    Task<OperationResult<IReadOnlyList<ReleaseSummary>>> GetAllReleasesAsync(CancellationToken cancellationToken);
}
