namespace UBumper.Domain.Results;

/// <summary>
/// Describes an expected failure.
/// </summary>
/// <param name="Kind">The kind of failure.</param>
/// <param name="Message">A human-readable message.</param>
/// <param name="Code">The source's own error code, such as the Unity CLI's <c>RELEASE_NOT_FOUND</c>, when it gave one.</param>
public sealed record OperationError(ErrorKind Kind, string Message, string? Code = null);
