using UBumper.Domain.Results;

namespace UBumper.Scheduling.Tests.TestSupport;

/// <summary>
/// One report the scheduler made.
/// </summary>
internal sealed record ObservedEvent(ObservedEventKind Kind, DateTimeOffset? At, OperationError? Error = null);
