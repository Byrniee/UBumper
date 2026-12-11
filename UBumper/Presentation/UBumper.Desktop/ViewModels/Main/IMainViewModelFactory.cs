namespace UBumper.Desktop.ViewModels.Main;

/// <summary>
/// Creates the main window's view model.
/// </summary>
internal interface IMainViewModelFactory
{
    /// <summary>
    /// Creates the main window's view model.
    /// </summary>
    /// <returns>The view model, empty until refreshed.</returns>
    MainViewModel Create();
}
