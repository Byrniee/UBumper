using UBumper.Domain.Results;

namespace UBumper.Application.Startup;

/// <summary>
/// Makes the operating system's start-at-login entry match a setting. Shared by the use cases that save the
/// settings and that re-sync the entry when U-Bumper starts.
/// </summary>
internal interface IStartAtLoginApplier
{
    /// <summary>
    /// Creates or repairs the entry when <paramref name="enabled"/> is set, and removes it otherwise. An entry
    /// that points at a different or missing executable is replaced or removed.
    /// </summary>
    /// <param name="enabled">Whether U-Bumper should start at login.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>Whether the entry was changed, or a failure whose message says what could not be done.</returns>
    Task<OperationResult<bool>> ApplyAsync(bool enabled, CancellationToken cancellationToken);
}
