using Avalonia.Threading;

namespace UBumper.Desktop.Services;

/// <summary>
/// Runs work on Avalonia's UI thread.
/// </summary>
internal sealed class AvaloniaUiDispatcher : IUiDispatcher
{
    /// <inheritdoc />
    public void Post(Action action)
    {
        Dispatcher.UIThread.Post(action);
    }
}
