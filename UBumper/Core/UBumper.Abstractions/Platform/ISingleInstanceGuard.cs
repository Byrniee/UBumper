namespace UBumper.Abstractions.Platform;

/// <summary>
/// Makes sure only one copy of U-Bumper runs for the user. Disposing it releases the claim.
/// </summary>
public interface ISingleInstanceGuard : IDisposable
{
    /// <summary>
    /// Claims the single-instance lock.
    /// </summary>
    /// <returns><see langword="true"/> when this process now holds it; <see langword="false"/> when another
    /// copy holds it.</returns>
    bool TryAcquire();
}
