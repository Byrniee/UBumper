using Avalonia.Controls;
using UBumper.Desktop.Services;
using UBumper.Desktop.ViewModels.Settings;

namespace UBumper.Desktop.Views;

/// <summary>
/// The Settings window.
/// </summary>
internal sealed partial class SettingsWindow : Window, ISettingsWindow
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SettingsWindow"/> class.
    /// </summary>
    public SettingsWindow()
    {
        InitializeComponent();
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="SettingsWindow"/> class bound to a view model.
    /// </summary>
    /// <param name="viewModel">The view model.</param>
    public SettingsWindow(SettingsViewModel viewModel)
        : this()
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        DataContext = viewModel;
        viewModel.CloseRequested += (_, _) => Close();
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
