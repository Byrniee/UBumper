using UBumper.Domain.Editors;
using UBumper.Domain.Releases;
using UBumper.Domain.Results;

namespace UBumper.Application.Releases;

/// <summary>
/// Reads Unity's whole release list through <see cref="IEditorCatalog"/>, 100 releases per page. The list held
/// about 1,500 releases in December 2026; reading stops after <see cref="MaximumPages"/> pages in case paging
/// never ends.
/// </summary>
internal sealed class ReleaseListReader : IReleaseListReader
{
    /// <summary>
    /// How many releases to ask for per page.
    /// </summary>
    internal const int PageSize = 100;

    /// <summary>
    /// The most pages read in one go.
    /// </summary>
    internal const int MaximumPages = 50;

    private readonly IEditorCatalog _catalog;

    /// <summary>
    /// Initializes a new instance of the <see cref="ReleaseListReader"/> class.
    /// </summary>
    /// <param name="catalog">Reads the release pages.</param>
    public ReleaseListReader(IEditorCatalog catalog)
    {
        _catalog = catalog;
    }

    /// <inheritdoc />
    public async Task<OperationResult<IReadOnlyList<ReleaseSummary>>> GetAllReleasesAsync(CancellationToken cancellationToken)
    {
        List<ReleaseSummary> releases = [];
        int offset = 0;
        for (int page = 0; page < MaximumPages; page++)
        {
            OperationResult<ReleasePage> result = await _catalog
                .GetReleasesAsync(new ReleaseQuery(PageSize, offset), cancellationToken)
                .ConfigureAwait(false);
            if (!result.IsSuccess)
            {
                return OperationResult<IReadOnlyList<ReleaseSummary>>.Failure(result.Error);
            }

            releases.AddRange(result.Value.Items);
            if (result.Value.Items.Count == 0 || result.Value.NextOffset is not int next || next <= offset)
            {
                break;
            }

            offset = next;
        }

        return OperationResult<IReadOnlyList<ReleaseSummary>>.Success(releases);
    }
}
