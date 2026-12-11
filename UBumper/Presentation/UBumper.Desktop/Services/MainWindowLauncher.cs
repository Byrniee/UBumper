using UBumper.Desktop.ViewModels.Main;
using UBumper.Domain.Versions;

namespace UBumper.Desktop.Services;

/// <summary>
/// Opens the main window, keeping one at most, and passes it the tray's state.
/// </summary>
internal sealed class MainWindowLauncher : IMainWindowLauncher
{
    private readonly IMainViewModelFactory _viewModelFactory;
    private readonly IMainWindowFactory _windowFactory;
    private UpdatesSnapshot _snapshot = UpdatesSnapshot.Empty;
    private IMainWindow? _window;
    private MainViewModel? _viewModel;

    /// <summary>
    /// Initializes a new instance of the <see cref="MainWindowLauncher"/> class.
    /// </summary>
    /// <param name="viewModelFactory">Creates the window's view model.</param>
    /// <param name="windowFactory">Creates the window.</param>
    public MainWindowLauncher(IMainViewModelFactory viewModelFactory, IMainWindowFactory windowFactory)
    {
        _viewModelFactory = viewModelFactory;
        _windowFactory = windowFactory;
    }

    /// <inheritdoc />
    public void Show(EditorVersion? target = null, ReleaseLine? news = null)
    {
        if (_window is not null && _viewModel is not null)
        {
            _viewModel.Select(target, news);
            _window.BringToFront();
            return;
        }

        MainViewModel viewModel = _viewModelFactory.Create();
        viewModel.Refresh(_snapshot);
        viewModel.Select(target, news);
        IMainWindow window = _windowFactory.Create(viewModel);
        window.Closed += (_, _) =>
        {
            viewModel.OnClosed();
            if (ReferenceEquals(_window, window))
            {
                _window = null;
                _viewModel = null;
            }
        };

        _window = window;
        _viewModel = viewModel;
        window.Show();
        window.BringToFront();
    }

    /// <inheritdoc />
    public void Refresh(UpdatesSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        _snapshot = snapshot;
        _viewModel?.Refresh(snapshot);
    }
}
