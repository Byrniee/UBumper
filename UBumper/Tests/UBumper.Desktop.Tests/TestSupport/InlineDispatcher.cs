using UBumper.Desktop.Services;

namespace UBumper.Desktop.Tests.TestSupport;

/// <summary>
/// Runs "UI thread" work at once, on the calling thread.
/// </summary>
internal sealed class InlineDispatcher : IUiDispatcher
{
    public void Post(Action action)
    {
        action();
    }
}
