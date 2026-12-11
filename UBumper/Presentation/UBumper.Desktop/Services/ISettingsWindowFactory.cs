using UBumper.Desktop.ViewModels.Settings;

namespace UBumper.Desktop.Services;

/// <summary>
/// Creates the Settings window for a view model.
/// </summary>
internal interface ISettingsWindowFactory
{
    /// <summary>
    /// Creates a window, not yet shown, bound to a view model.
    /// </summary>
    /// <param name="viewModel">The view model.</param>
    /// <returns>The window.</returns>
    ISettingsWindow Create(SettingsViewModel viewModel);
}
