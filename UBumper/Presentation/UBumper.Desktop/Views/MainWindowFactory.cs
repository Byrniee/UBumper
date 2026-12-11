using UBumper.Desktop.Services;
using UBumper.Desktop.ViewModels.Main;

namespace UBumper.Desktop.Views;

/// <summary>
/// Creates the Avalonia main window.
/// </summary>
internal sealed class MainWindowFactory : IMainWindowFactory
{
    /// <inheritdoc />
    public IMainWindow Create(MainViewModel viewModel)
    {
        return new MainWindow(viewModel);
    }
}
