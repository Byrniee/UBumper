using UBumper.Abstractions.Platform;
using UBumper.Domain.Results;
using UBumper.Domain.Startup;

namespace UBumper.Application.Startup;

/// <summary>
/// Makes the start-at-login entry match a setting, touching it only when it does not already match. While the data
/// folder is overridden (a manual test run) the entry is never touched, because it belongs to the installed copy.
/// </summary>
internal sealed class StartAtLoginApplier : IStartAtLoginApplier
{
    private readonly IStartAtLoginEntry _entry;
    private readonly IDataFolder _dataFolder;

    /// <summary>
    /// Initializes a new instance of the <see cref="StartAtLoginApplier"/> class.
    /// </summary>
    /// <param name="entry">The operating system's entry.</param>
    /// <param name="dataFolder">The data folder, which says whether this is a manual test run.</param>
    public StartAtLoginApplier(IStartAtLoginEntry entry, IDataFolder dataFolder)
    {
        _entry = entry;
        _dataFolder = dataFolder;
    }

    /// <inheritdoc />
    public async Task<OperationResult<bool>> ApplyAsync(bool enabled, CancellationToken cancellationToken)
    {
        if (_dataFolder.IsOverridden)
        {
            return OperationResult<bool>.Success(false);
        }

        OperationResult<StartAtLoginEntryState> state = await _entry.GetStateAsync(cancellationToken).ConfigureAwait(false);
        if (!state.IsSuccess)
        {
            return Fail("Could not read the start-at-login entry", state.Error);
        }

        if (enabled)
        {
            if (state.Value == StartAtLoginEntryState.Current)
            {
                return OperationResult<bool>.Success(false);
            }

            OperationResult written = await _entry.WriteAsync(cancellationToken).ConfigureAwait(false);
            return written.IsSuccess
                ? OperationResult<bool>.Success(true)
                : Fail("Could not turn on start at login", written.Error);
        }

        if (state.Value == StartAtLoginEntryState.None)
        {
            return OperationResult<bool>.Success(false);
        }

        OperationResult removed = await _entry.RemoveAsync(cancellationToken).ConfigureAwait(false);
        return removed.IsSuccess
            ? OperationResult<bool>.Success(true)
            : Fail("Could not turn off start at login", removed.Error);
    }

    private static OperationResult<bool> Fail(string what, OperationError error)
    {
        return OperationResult<bool>.Failure(error with { Message = $"{what}: {error.Message}" });
    }
}
