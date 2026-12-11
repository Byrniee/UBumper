using Avalonia.Controls;
using UBumper.Desktop.Services;
using UBumper.Desktop.ViewModels.Main;

namespace UBumper.Desktop.Views;

/// <summary>
/// The main window: release lines on the left, the selected line's projects on the right.
/// </summary>
internal sealed partial class MainWindow : Window, IMainWindow
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MainWindow"/> class. Used by the designer.
    /// </summary>
    public MainWindow()
    {
        InitializeComponent();
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="MainWindow"/> class.
    /// </summary>
    /// <param name="viewModel">The window's view model.</param>
    public MainWindow(MainViewModel viewModel)
        : this()
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        DataContext = viewModel;
    }

    /// <inheritdoc />
    public void BringToFront()
    {
        if (WindowState == WindowState.Minimized)
        {
            WindowState = WindowState.Normal;
        }

        // Activate alone may only flash the taskbar button; a brief Topmost lifts the window above the others.
        Topmost = true;
        Activate();
        Topmost = false;
    }
}
