namespace UBumper.Persistence.Files;

/// <summary>
/// The operating system family, which decides where settings are kept.
/// </summary>
internal enum HostPlatform
{
    /// <summary>
    /// Windows.
    /// </summary>
    Windows = 0,

    /// <summary>
    /// macOS.
    /// </summary>
    MacOS = 1,

    /// <summary>
    /// Linux and other Unix-like systems.
    /// </summary>
    Linux = 2,
}
