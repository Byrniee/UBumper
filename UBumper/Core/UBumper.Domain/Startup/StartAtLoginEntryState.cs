namespace UBumper.Domain.Startup;

/// <summary>
/// What the operating system's start-at-login entry for U-Bumper looks like.
/// </summary>
public enum StartAtLoginEntryState
{
    /// <summary>
    /// There is no entry: U-Bumper does not start at login.
    /// </summary>
    None = 0,

    /// <summary>
    /// The entry starts this copy of U-Bumper.
    /// </summary>
    Current = 1,

    /// <summary>
    /// There is an entry, but it points at a different or missing executable, or was changed by hand.
    /// </summary>
    Stale = 2,
}
