using UBumper.Domain.Editors;

namespace UBumper.UnityCli.Tests.TestSupport;

/// <summary>
/// Records install progress reports at once, on the reporting thread.
/// </summary>
internal sealed class RecordingProgress : IProgress<InstallProgress>
{
    public List<InstallProgress> Reports { get; } = [];

    public void Report(InstallProgress value)
    {
        Reports.Add(value);
    }
}
