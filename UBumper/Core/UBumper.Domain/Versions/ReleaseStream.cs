namespace UBumper.Domain.Versions;

/// <summary>
/// The release stream of a Unity editor version, taken from the letter in the version string
/// (for example the <c>f</c> in <c>6000.3.27f2</c>). Values are declared in release order.
/// </summary>
public enum ReleaseStream
{
    /// <summary>
    /// An experimental build (<c>x</c>).
    /// </summary>
    Experimental = 0,

    /// <summary>
    /// An alpha release (<c>a</c>).
    /// </summary>
    Alpha = 1,

    /// <summary>
    /// A beta release (<c>b</c>).
    /// </summary>
    Beta = 2,

    /// <summary>
    /// A final (official) release (<c>f</c>).
    /// </summary>
    Final = 3,

    /// <summary>
    /// A legacy patch release (<c>p</c>), which follows the final release of the same patch number.
    /// </summary>
    Patch = 4,
}
