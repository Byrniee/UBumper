using System.Diagnostics.CodeAnalysis;

namespace UBumper.Domain.Results;

/// <summary>
/// The outcome of an operation that returns a value: the value, or an expected failure.
/// </summary>
/// <typeparam name="T">The type of the value.</typeparam>
public sealed class OperationResult<T>
{
    private OperationResult(T? value, OperationError? error)
    {
        Value = value;
        Error = error;
    }

    /// <summary>
    /// Gets the value, or the default when the operation failed.
    /// </summary>
    public T? Value { get; }

    /// <summary>
    /// Gets the failure, or <see langword="null"/> when the operation succeeded.
    /// </summary>
    public OperationError? Error { get; }

    /// <summary>
    /// Gets a value indicating whether the operation succeeded.
    /// </summary>
    [MemberNotNullWhen(true, nameof(Value))]
    [MemberNotNullWhen(false, nameof(Error))]
    public bool IsSuccess => Error is null;

    /// <summary>
    /// Creates a successful result.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>A successful result.</returns>
    public static OperationResult<T> Success(T value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return new OperationResult<T>(value, null);
    }

    /// <summary>
    /// Creates a failed result.
    /// </summary>
    /// <param name="error">The failure.</param>
    /// <returns>A failed result.</returns>
    public static OperationResult<T> Failure(OperationError error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new OperationResult<T>(default, error);
    }

    /// <summary>
    /// Creates a failed result.
    /// </summary>
    /// <param name="kind">The kind of failure.</param>
    /// <param name="message">A human-readable message.</param>
    /// <param name="code">The source's own error code, if any.</param>
    /// <returns>A failed result.</returns>
    public static OperationResult<T> Failure(ErrorKind kind, string message, string? code = null)
    {
        return new OperationResult<T>(default, new OperationError(kind, message, code));
    }
}
