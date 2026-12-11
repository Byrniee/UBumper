namespace UBumper.Application.Tests.TestSupport;

/// <summary>
/// An <see cref="IProgress{T}"/> that records every report at once, on the reporting thread.
/// </summary>
/// <typeparam name="T">The report type.</typeparam>
internal sealed class RecordingProgress<T> : IProgress<T>
{
    public List<T> Reports { get; } = [];

    public void Report(T value)
    {
        Reports.Add(value);
    }
}
