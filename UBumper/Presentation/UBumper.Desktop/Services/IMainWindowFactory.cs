using UBumper.Desktop.ViewModels.Main;

namespace UBumper.Desktop.Services;

/// <summary>
/// Creates the main window.
/// </summary>
internal interface IMainWindowFactory
{
    /// <summary>
    /// Creates the main window for a view model.
    /// </summary>
    /// <param name="viewModel">The window's view model.</param>
    /// <returns>The window, not yet shown.</returns>
    IMainWindow Create(MainViewModel viewModel);
}
