namespace UBumper.UnityCli.Process;

/// <summary>
/// The Unity CLI exit codes U-Bumper branches on (from the CLI's exit-code table).
/// </summary>
internal static class CliExitCode
{
    /// <summary>
    /// The command succeeded.
    /// </summary>
    public const int Success = 0;

    /// <summary>
    /// A usage error: an unknown command or option, or a bad value.
    /// </summary>
    public const int BadArguments = 2;

    /// <summary>
    /// The command failed and no more specific code names why.
    /// </summary>
    public const int CommandFailed = 6;

    /// <summary>
    /// A required service could not be reached.
    /// </summary>
    public const int NetworkUnreachable = 7;

    /// <summary>
    /// Another process holds the install lock.
    /// </summary>
    public const int InstallLocked = 9;

    /// <summary>
    /// What the command names does not exist: a project, a release, a module.
    /// </summary>
    public const int NotFound = 11;

    /// <summary>
    /// An operation ran out of time.
    /// </summary>
    public const int Timeout = 14;
}
