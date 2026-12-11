namespace UBumper.Desktop.Services;

/// <summary>
/// Runs work on the UI thread.
/// </summary>
internal interface IUiDispatcher
{
    /// <summary>
    /// Queues work to run on the UI thread.
    /// </summary>
    /// <param name="action">The work.</param>
    void Post(Action action);
}
