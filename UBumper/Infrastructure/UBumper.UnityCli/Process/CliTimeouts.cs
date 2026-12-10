namespace UBumper.UnityCli.Process;

/// <summary>
/// How long each kind of <c>unity</c> command may run before it is killed.
/// </summary>
internal static class CliTimeouts
{
    /// <summary>
    /// Listings and lookups, some of which call Unity's release service.
    /// </summary>
    public static readonly TimeSpan Query = TimeSpan.FromMinutes(2);

    /// <summary>
    /// An editor install: a multi-GB download followed by the installer.
    /// </summary>
    public static readonly TimeSpan Install = TimeSpan.FromHours(3);

    /// <summary>
    /// An editor uninstall.
    /// </summary>
    public static readonly TimeSpan Uninstall = TimeSpan.FromMinutes(30);

    /// <summary>
    /// A full project upgrade: the editor imports and upgrades the whole project.
    /// </summary>
    public static readonly TimeSpan ProjectUpgrade = TimeSpan.FromHours(2);
}
