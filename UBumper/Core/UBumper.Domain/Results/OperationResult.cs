using System.Diagnostics.CodeAnalysis;

namespace UBumper.Domain.Results;

/// <summary>
/// The outcome of an operation that returns no value: success, or an expected failure.
/// </summary>
public sealed class OperationResult
{
    private static readonly OperationResult SuccessResult = new(null);

    private OperationResult(OperationError? error)
    {
        Error = error;
    }

    /// <summary>
    /// Gets the failure, or <see langword="null"/> when the operation succeeded.
    /// </summary>
    public OperationError? Error { get; }

    /// <summary>
    /// Gets a value indicating whether the operation succeeded.
    /// </summary>
    [MemberNotNullWhen(false, nameof(Error))]
    public bool IsSuccess => Error is null;

    /// <summary>
    /// Creates a successful result.
    /// </summary>
    /// <returns>A successful result.</returns>
    public static OperationResult Success()
    {
        return SuccessResult;
    }

    /// <summary>
    /// Creates a failed result.
    /// </summary>
    /// <param name="error">The failure.</param>
    /// <returns>A failed result.</returns>
    public static OperationResult Failure(OperationError error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new OperationResult(error);
    }

    /// <summary>
    /// Creates a failed result.
    /// </summary>
    /// <param name="kind">The kind of failure.</param>
    /// <param name="message">A human-readable message.</param>
    /// <param name="code">The source's own error code, if any.</param>
    /// <returns>A failed result.</returns>
    public static OperationResult Failure(ErrorKind kind, string message, string? code = null)
    {
        return new OperationResult(new OperationError(kind, message, code));
    }
}
