using FluentValidation.Results;
using UBumper.Domain.Results;

namespace UBumper.Application.Mapping;

/// <summary>
/// Maps <see cref="ValidationResult"/> to <see cref="OperationError"/>.
/// </summary>
internal static class ValidationResultMapping
{
    /// <summary>
    /// Maps a failed validation to an <see cref="ErrorKind.InvalidRequest"/> error listing every message.
    /// </summary>
    /// <param name="result">The failed validation.</param>
    /// <returns>The error.</returns>
    public static OperationError MapToOperationError(this ValidationResult result)
    {
        return new OperationError(ErrorKind.InvalidRequest, string.Join(" ", result.Errors.Select(error => error.ErrorMessage)));
    }
}
