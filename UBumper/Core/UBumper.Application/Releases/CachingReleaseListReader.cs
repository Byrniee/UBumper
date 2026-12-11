using UBumper.Domain.Releases;
using UBumper.Domain.Results;

namespace UBumper.Application.Releases;

/// <summary>
/// Keeps the last release list that was read successfully for <see cref="CacheDuration"/>, so a background check
/// does not page through the whole list (about 15 CLI calls) every time. Failures are not kept: the next call
/// tries again.
/// </summary>
internal sealed class CachingReleaseListReader : IReleaseListReader, IDisposable
{
    /// <summary>
    /// How long a release list is reused.
    /// </summary>
    internal static readonly TimeSpan CacheDuration = TimeSpan.FromHours(12);

    private readonly IReleaseListReader _inner;
    private readonly TimeProvider _timeProvider;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private IReadOnlyList<ReleaseSummary>? _releases;
    private DateTimeOffset _readAt;

    /// <summary>
    /// Initializes a new instance of the <see cref="CachingReleaseListReader"/> class.
    /// </summary>
    /// <param name="inner">Reads the list when the cached copy is missing or too old.</param>
    /// <param name="timeProvider">Gives the current time.</param>
    public CachingReleaseListReader(ReleaseListReader inner, TimeProvider timeProvider)
        : this((IReleaseListReader)inner, timeProvider)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="CachingReleaseListReader"/> class.
    /// </summary>
    /// <param name="inner">Reads the list when the cached copy is missing or too old.</param>
    /// <param name="timeProvider">Gives the current time.</param>
    internal CachingReleaseListReader(IReleaseListReader inner, TimeProvider timeProvider)
    {
        _inner = inner;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public async Task<OperationResult<IReadOnlyList<ReleaseSummary>>> GetAllReleasesAsync(CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            DateTimeOffset now = _timeProvider.GetUtcNow();
            if (_releases is not null && now - _readAt < CacheDuration && now >= _readAt)
            {
                return OperationResult<IReadOnlyList<ReleaseSummary>>.Success(_releases);
            }

            OperationResult<IReadOnlyList<ReleaseSummary>> result = await _inner.GetAllReleasesAsync(cancellationToken).ConfigureAwait(false);
            if (result.IsSuccess)
            {
                _releases = result.Value;
                _readAt = _timeProvider.GetUtcNow();
            }

            return result;
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _gate.Dispose();
    }
}
