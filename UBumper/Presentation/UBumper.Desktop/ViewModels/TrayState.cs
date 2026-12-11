namespace UBumper.Desktop.ViewModels;

/// <summary>
/// What the tray icon's status line says.
/// </summary>
internal enum TrayState
{
    /// <summary>
    /// No check has finished yet.
    /// </summary>
    Starting = 0,

    /// <summary>
    /// The last check found nothing to install.
    /// </summary>
    UpToDate = 1,

    /// <summary>
    /// Patch updates are waiting.
    /// </summary>
    UpdatesAvailable = 2,

    /// <summary>
    /// The Unity CLI was not found.
    /// </summary>
    CliNotFound = 3,

    /// <summary>
    /// The Unity CLI is older than U-Bumper supports.
    /// </summary>
    CliTooOld = 4,

    /// <summary>
    /// The last check failed.
    /// </summary>
    CheckFailed = 5,
}
