using Avalonia.Controls;
using UBumper.Desktop.Services;
using UBumper.Desktop.ViewModels.UpdateFlow;

namespace UBumper.Desktop.Views;

/// <summary>
/// The Update window: install, choose projects, upgrade, summary.
/// </summary>
internal sealed partial class UpdateWindow : Window, IUpdateWindow
{
    /// <summary>
    /// Initializes a new instance of the <see cref="UpdateWindow"/> class.
    /// </summary>
    public UpdateWindow()
    {
        InitializeComponent();
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="UpdateWindow"/> class bound to a view model.
    /// </summary>
    /// <param name="viewModel">The view model.</param>
    public UpdateWindow(UpdateViewModel viewModel)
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
