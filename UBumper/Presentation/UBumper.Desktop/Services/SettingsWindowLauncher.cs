using UBumper.Desktop.ViewModels.Settings;

namespace UBumper.Desktop.Services;

/// <summary>
/// Opens the Settings window. Only one is open at a time: asking again brings the open one to the front.
/// </summary>
internal sealed class SettingsWindowLauncher : ISettingsLauncher
{
    private readonly ISettingsViewModelFactory _viewModelFactory;
    private readonly ISettingsWindowFactory _windowFactory;
    private ISettingsWindow? _window;

    /// <summary>
    /// Initializes a new instance of the <see cref="SettingsWindowLauncher"/> class.
    /// </summary>
    /// <param name="viewModelFactory">Creates the window's view model.</param>
    /// <param name="windowFactory">Creates the window.</param>
    public SettingsWindowLauncher(ISettingsViewModelFactory viewModelFactory, ISettingsWindowFactory windowFactory)
    {
        _viewModelFactory = viewModelFactory;
        _windowFactory = windowFactory;
    }

    /// <inheritdoc />
    public void Launch()
    {
        if (_window is not null)
        {
            _window.BringToFront();
            return;
        }

        SettingsViewModel viewModel = _viewModelFactory.Create();
        ISettingsWindow window = _windowFactory.Create(viewModel);
        window.Closed += (_, _) =>
        {
            viewModel.OnClosed();
            if (ReferenceEquals(_window, window))
            {
                _window = null;
            }
        };

        _window = window;
        window.Show();
        window.BringToFront();
        _ = viewModel.LoadCommand.ExecuteAsync(null);
    }
}
