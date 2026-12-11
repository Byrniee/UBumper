using UBumper.Domain.Results;
using UBumper.Domain.Startup;

namespace UBumper.Application.Tests.TestSupport;

/// <summary>
/// An in-memory start-at-login entry: writing makes it current, removing makes it none, and each operation can be
/// set to fail.
/// </summary>
internal sealed class FakeStartAtLoginEntry : IStartAtLoginEntry
{
    public StartAtLoginEntryState State { get; set; }

    public OperationError? ReadError { get; set; }

    public OperationError? WriteError { get; set; }

    public OperationError? RemoveError { get; set; }

    public int Writes { get; private set; }

    public int Removes { get; private set; }

    public Task<OperationResult<StartAtLoginEntryState>> GetStateAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(ReadError is null
            ? OperationResult<StartAtLoginEntryState>.Success(State)
            : OperationResult<StartAtLoginEntryState>.Failure(ReadError));
    }

    public Task<OperationResult> WriteAsync(CancellationToken cancellationToken)
    {
        Writes++;
        if (WriteError is not null)
        {
            return Task.FromResult(OperationResult.Failure(WriteError));
        }

        State = StartAtLoginEntryState.Current;
        return Task.FromResult(OperationResult.Success());
    }

    public Task<OperationResult> RemoveAsync(CancellationToken cancellationToken)
    {
        Removes++;
        if (RemoveError is not null)
        {
            return Task.FromResult(OperationResult.Failure(RemoveError));
        }

        State = StartAtLoginEntryState.None;
        return Task.FromResult(OperationResult.Success());
    }
}
