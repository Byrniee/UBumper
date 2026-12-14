using UBumper.Desktop.ViewModels.Main;
using UBumper.Domain.Versions;

namespace UBumper.Desktop.Services;

/// <summary>
/// Opens the main window, keeping one at most, and keeps it up to date with the tray.
/// </summary>
internal interface IMainWindowLauncher
{
    /// <summary>
    /// Opens the main window, or brings it to the front, and selects a page.
    /// </summary>
    /// <param name="target">The patch whose release line to show, if any.</param>
    /// <param name="news">The minor release line to show, if any.</param>
    void Show(EditorVersion? target = null, ReleaseLine? news = null);

    /// <summary>
    /// Opens the window, or brings it to the front, on the page about the newer U-Bumper.
    /// </summary>
    void ShowAppRelease();

    /// <summary>
    /// Passes the tray's latest state to the window, and keeps it for the next time the window opens.
    /// </summary>
    /// <param name="snapshot">What the tray knows.</param>
    void Refresh(UpdatesSnapshot snapshot);
}
