namespace UBumper.Desktop.Services;

/// <summary>
/// Opens the Settings window.
/// </summary>
internal interface ISettingsLauncher
{
    /// <summary>
    /// Opens the window, or brings it to the front when it is already open. Called on the UI thread.
    /// </summary>
    void Launch();
}
