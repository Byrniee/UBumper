using UBumper.Domain.Results;
using UBumper.Domain.Startup;

namespace UBumper.Application.Startup;

/// <summary>
/// Makes the start-at-login entry match a setting, touching it only when it does not already match.
/// </summary>
internal sealed class StartAtLoginApplier : IStartAtLoginApplier
{
    private readonly IStartAtLoginEntry _entry;

    /// <summary>
    /// Initializes a new instance of the <see cref="StartAtLoginApplier"/> class.
    /// </summary>
    /// <param name="entry">The operating system's entry.</param>
    public StartAtLoginApplier(IStartAtLoginEntry entry)
    {
        _entry = entry;
    }

    /// <inheritdoc />
    public async Task<OperationResult<bool>> ApplyAsync(bool enabled, CancellationToken cancellationToken)
    {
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
