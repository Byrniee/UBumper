namespace UBumper.Desktop.Services;

/// <summary>
/// The main window, as its launcher sees it.
/// </summary>
internal interface IMainWindow
{
    /// <summary>
    /// Raised when the window has closed.
    /// </summary>
    event EventHandler? Closed;

    /// <summary>
    /// Shows the window.
    /// </summary>
    void Show();

    /// <summary>
    /// Brings the window in front of the others, restoring it if minimised.
    /// </summary>
    void BringToFront();
}
