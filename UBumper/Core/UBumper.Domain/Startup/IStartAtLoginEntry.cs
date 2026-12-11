using UBumper.Domain.Results;

namespace UBumper.Domain.Startup;

/// <summary>
/// The operating system's entry that starts U-Bumper when the user logs in: a <c>Run</c> registry value on
/// Windows, a LaunchAgent on macOS, an autostart <c>.desktop</c> file on Linux.
/// </summary>
public interface IStartAtLoginEntry
{
    /// <summary>
    /// Reads the entry.
    /// </summary>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>Whether there is an entry and whether it starts this copy of U-Bumper, or the failure.</returns>
    Task<OperationResult<StartAtLoginEntryState>> GetStateAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Creates the entry, or replaces one, so that it starts this copy of U-Bumper.
    /// </summary>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>Success, or the failure.</returns>
    Task<OperationResult> WriteAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Removes the entry, wherever it points. Succeeds when there is none.
    /// </summary>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>Success, or the failure.</returns>
    Task<OperationResult> RemoveAsync(CancellationToken cancellationToken);
}
