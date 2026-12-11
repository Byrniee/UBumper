namespace UBumper.Scheduling.Tests.TestSupport;

/// <summary>
/// The kinds of report the scheduler makes.
/// </summary>
internal enum ObservedEventKind
{
    Started,
    Completed,
    Failed,
    CliUnavailable,
    Scheduled,
}
