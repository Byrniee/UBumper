namespace UBumper.Domain.Preferences;

/// <summary>
/// The colour scheme of U-Bumper's windows.
/// </summary>
public enum AppTheme
{
    /// <summary>
    /// Follow the operating system's light or dark setting.
    /// </summary>
    System = 0,

    /// <summary>
    /// Always light.
    /// </summary>
    Light = 1,

    /// <summary>
    /// Always dark.
    /// </summary>
    Dark = 2,
}
