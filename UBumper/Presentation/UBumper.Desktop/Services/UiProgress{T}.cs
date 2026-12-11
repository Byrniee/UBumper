namespace UBumper.Desktop.Services;

/// <summary>
/// An <see cref="IProgress{T}"/> that hands each report to the UI thread, whichever thread reports it.
/// </summary>
/// <typeparam name="T">The report type.</typeparam>
internal sealed class UiProgress<T> : IProgress<T>
{
    private readonly IUiDispatcher _dispatcher;
    private readonly Action<T> _handler;

    /// <summary>
    /// Initializes a new instance of the <see cref="UiProgress{T}"/> class.
    /// </summary>
    /// <param name="dispatcher">Runs the handler on the UI thread.</param>
    /// <param name="handler">Applies a report.</param>
    public UiProgress(IUiDispatcher dispatcher, Action<T> handler)
    {
        _dispatcher = dispatcher;
        _handler = handler;
    }

    /// <inheritdoc />
    public void Report(T value)
    {
        _dispatcher.Post(() => _handler(value));
    }
}
