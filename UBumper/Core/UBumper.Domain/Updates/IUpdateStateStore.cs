using UBumper.Domain.Results;

namespace UBumper.Domain.Updates;

/// <summary>
/// Loads and saves the <see cref="UpdateState"/>.
/// </summary>
public interface IUpdateStateStore
{
    /// <summary>
    /// Loads the state. When nothing has been saved yet, or what was saved cannot be read, returns
    /// <see cref="UpdateState.Empty"/>.
    /// </summary>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>The state, or the failure when the store cannot be reached at all.</returns>
    Task<OperationResult<UpdateState>> LoadAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Saves the state, replacing what was saved before.
    /// </summary>
    /// <param name="state">The state to save.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>Success, or the failure.</returns>
    Task<OperationResult> SaveAsync(UpdateState state, CancellationToken cancellationToken);
}
