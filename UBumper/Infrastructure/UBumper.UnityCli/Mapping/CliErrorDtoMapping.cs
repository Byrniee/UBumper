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
        return new OperationError(MapToErrorKind(exitCode, error?.Code, error?.Message), message, error?.Code);
    }

    private static ErrorKind MapToErrorKind(int exitCode, string? code, string? message)
    {
        // A module licence that a non-interactive run may not accept on its own. The CLI's message key is
        // INSTALL_EULA_REQUIRED_NON_INTERACTIVE; the error code it surfaces under was not seen in a real run, so
        // any EULA code, or a message that points at --accept-eula, counts.
        if ((code is not null && code.Contains("EULA", StringComparison.OrdinalIgnoreCase))
            || (message is not null && message.Contains("--accept-eula", StringComparison.OrdinalIgnoreCase)))
        {
            return ErrorKind.LicenceAcceptanceRequired;
        }

        // Files only an administrator can delete, and a non-interactive run cannot ask for the password. Seen as
        // UNINSTALL_ELEVATION_NEEDS_TERMINAL with exit code 2, which would otherwise read as a usage error.
        if (code is not null && code.Contains("ELEVATION", StringComparison.OrdinalIgnoreCase))
        {
            return ErrorKind.ElevationRequired;
        }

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
