using UBumper.Abstractions.Updates.CheckForUpdates;
using UBumper.Desktop.ViewModels.UpdateFlow;

namespace UBumper.Desktop.Services;

/// <summary>
/// Opens the Update window. Only one is open at a time: asking again, for any release line, brings the open one to
/// the front.
/// </summary>
internal sealed class UpdateWindowLauncher : IUpdateFlowLauncher
{
    private readonly IUpdateViewModelFactory _viewModelFactory;
    private readonly IUpdateWindowFactory _windowFactory;
    private IUpdateWindow? _window;

    /// <summary>
    /// Initializes a new instance of the <see cref="UpdateWindowLauncher"/> class.
    /// </summary>
    /// <param name="viewModelFactory">Creates the window's view model.</param>
    /// <param name="windowFactory">Creates the window.</param>
    public UpdateWindowLauncher(IUpdateViewModelFactory viewModelFactory, IUpdateWindowFactory windowFactory)
    {
        _viewModelFactory = viewModelFactory;
        _windowFactory = windowFactory;
    }

    /// <inheritdoc />
    public Task LaunchAsync(PatchUpdate update, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(update);

        if (_window is not null)
        {
            _window.BringToFront();
            return Task.CompletedTask;
        }

        UpdateViewModel viewModel = _viewModelFactory.Create(update);
        IUpdateWindow window = _windowFactory.Create(viewModel);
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
        _ = viewModel.StartCommand.ExecuteAsync(null);
        return Task.CompletedTask;
    }
}
