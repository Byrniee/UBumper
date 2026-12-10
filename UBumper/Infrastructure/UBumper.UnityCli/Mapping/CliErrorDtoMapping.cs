using UBumper.Domain.Results;
using UBumper.UnityCli.Json;
using UBumper.UnityCli.Process;

namespace UBumper.UnityCli.Mapping;

/// <summary>
/// Maps Unity CLI errors to <see cref="OperationError"/>.
/// </summary>
internal static class CliErrorDtoMapping
{
    /// <summary>
    /// Maps the envelope's first error, together with the process exit code, to an <see cref="OperationError"/>.
    /// The exit code decides the kind; the error's own code is kept for callers that need more detail.
    /// </summary>
    /// <param name="error">The envelope's first error, if it had one.</param>
    /// <param name="exitCode">The process exit code.</param>
    /// <param name="command">The command that failed, for the fallback message.</param>
    /// <returns>The error.</returns>
    public static OperationError MapToOperationError(this CliErrorDto? error, int exitCode, string command)
    {
        string message = string.IsNullOrWhiteSpace(error?.Message)
            ? $"unity {command} failed with exit code {exitCode}."
            : error.Message;
        return new OperationError(MapToErrorKind(exitCode, error?.Code), message, error?.Code);
    }

    private static ErrorKind MapToErrorKind(int exitCode, string? code)
    {
        return exitCode switch
        {
            CliExitCode.BadArguments => ErrorKind.InvalidRequest,
            CliExitCode.NetworkUnreachable => ErrorKind.NetworkUnavailable,
            CliExitCode.InstallLocked => ErrorKind.Busy,
            CliExitCode.NotFound => ErrorKind.NotFound,
            CliExitCode.Timeout => ErrorKind.Timeout,
            _ when code is not null && (code.EndsWith("_NOT_FOUND", StringComparison.Ordinal) || code.EndsWith("_NOT_INSTALLED", StringComparison.Ordinal)) => ErrorKind.NotFound,
            _ => ErrorKind.Failed,
        };
    }
}
