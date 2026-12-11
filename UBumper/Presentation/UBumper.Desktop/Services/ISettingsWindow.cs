namespace UBumper.Desktop.Services;

/// <summary>
/// The Settings window, as the launcher sees it.
/// </summary>
internal interface ISettingsWindow
{
    /// <summary>
    /// Raised once the window has closed.
    /// </summary>
    event EventHandler? Closed;

    /// <summary>
    /// Shows the window.
    /// </summary>
    void Show();

    /// <summary>
    /// Restores the window if it is minimised and brings it in front of other windows.
    /// </summary>
    void BringToFront();
}
