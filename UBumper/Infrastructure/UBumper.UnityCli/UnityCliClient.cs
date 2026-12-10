using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Microsoft.Extensions.Logging;
using UBumper.Domain.Results;
using UBumper.UnityCli.Json;
using UBumper.UnityCli.Mapping;
using UBumper.UnityCli.Process;

namespace UBumper.UnityCli;

/// <summary>
/// Runs a <c>unity</c> command and reads its JSON envelope into an <see cref="OperationResult{T}"/>.
/// </summary>
internal sealed class UnityCliClient
{
    private readonly ICliRunner _runner;
    private readonly ILogger<UnityCliClient> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="UnityCliClient"/> class.
    /// </summary>
    /// <param name="runner">Runs the CLI.</param>
    /// <param name="logger">The logger.</param>
    public UnityCliClient(ICliRunner runner, ILogger<UnityCliClient> logger)
    {
        _runner = runner;
        _logger = logger;
    }

    /// <summary>
    /// Runs a command and returns its <c>data</c>.
    /// </summary>
    /// <typeparam name="TData">The shape of <c>data</c>.</typeparam>
    /// <param name="commandArguments">The command and its own arguments.</param>
    /// <param name="typeInfo">The JSON metadata for the envelope.</param>
    /// <param name="timeout">How long the command may run.</param>
    /// <param name="cancellationToken">Cancels the command.</param>
    /// <returns>The data, or the failure. A successful envelope without data is <see cref="ErrorKind.InvalidOutput"/>.</returns>
    public async Task<OperationResult<TData>> ExecuteAsync<TData>(
        IReadOnlyList<string> commandArguments,
        JsonTypeInfo<CliEnvelopeDto<TData>> typeInfo,
        TimeSpan timeout,
        CancellationToken cancellationToken)
    {
        OperationResult<CliEnvelopeDto<TData>> envelope = await RunAsync(commandArguments, typeInfo, timeout, cancellationToken).ConfigureAwait(false);
        if (!envelope.IsSuccess)
        {
            return OperationResult<TData>.Failure(envelope.Error);
        }

        if (envelope.Value.Data is null)
        {
            return OperationResult<TData>.Failure(ErrorKind.InvalidOutput, $"unity {Describe(commandArguments)} reported success but returned no data.");
        }

        return OperationResult<TData>.Success(envelope.Value.Data);
    }

    /// <summary>
    /// Runs a command whose <c>data</c> is not needed.
    /// </summary>
    /// <param name="commandArguments">The command and its own arguments.</param>
    /// <param name="timeout">How long the command may run.</param>
    /// <param name="cancellationToken">Cancels the command.</param>
    /// <returns>Success, or the failure.</returns>
    public async Task<OperationResult> ExecuteAsync(IReadOnlyList<string> commandArguments, TimeSpan timeout, CancellationToken cancellationToken)
    {
        OperationResult<CliEnvelopeDto<JsonElement>> envelope = await RunAsync(
            commandArguments,
            UnityCliJsonContext.Default.CliEnvelopeDtoJsonElement,
            timeout,
            cancellationToken).ConfigureAwait(false);
        return envelope.IsSuccess ? OperationResult.Success() : OperationResult.Failure(envelope.Error);
    }

    private static string Describe(IReadOnlyList<string> commandArguments)
    {
        return string.Join(' ', commandArguments.TakeWhile(argument => !argument.StartsWith('-')));
    }

    private async Task<OperationResult<CliEnvelopeDto<TData>>> RunAsync<TData>(
        IReadOnlyList<string> commandArguments,
        JsonTypeInfo<CliEnvelopeDto<TData>> typeInfo,
        TimeSpan timeout,
        CancellationToken cancellationToken)
    {
        OperationResult<CliProcessResult> run = await _runner.RunAsync(commandArguments, timeout, cancellationToken).ConfigureAwait(false);
        if (!run.IsSuccess)
        {
            return OperationResult<CliEnvelopeDto<TData>>.Failure(run.Error);
        }

        CliProcessResult process = run.Value;
        string command = Describe(commandArguments);
        CliEnvelopeDto<TData>? envelope = TryParse(process.StandardOutput, typeInfo, command);
        if (envelope is null)
        {
            // Stdout should always hold a complete envelope, even on failure. Without one, the exit code is all there is.
            if (process.ExitCode != CliExitCode.Success)
            {
                string detail = string.IsNullOrWhiteSpace(process.StandardError) ? $"exit code {process.ExitCode}" : process.StandardError.Trim();
                return OperationResult<CliEnvelopeDto<TData>>.Failure(((CliErrorDto?)null).MapToOperationError(process.ExitCode, command) with { Message = $"unity {command} failed: {detail}" });
            }

            return OperationResult<CliEnvelopeDto<TData>>.Failure(ErrorKind.InvalidOutput, $"unity {command} returned output that is not a JSON envelope.");
        }

        if (!envelope.Success)
        {
            CliErrorDto? error = envelope.Errors is { Count: > 0 } errors ? errors[0] : null;
            int exitCode = process.ExitCode == CliExitCode.Success ? CliExitCode.CommandFailed : process.ExitCode;
            return OperationResult<CliEnvelopeDto<TData>>.Failure(error.MapToOperationError(exitCode, command));
        }

        if (process.ExitCode != CliExitCode.Success)
        {
            // Seen once (exit 255 with success: true) when the reader closed the pipe early. The envelope is
            // complete, so it is trusted.
            _logger.LogWarning("unity {Command} reported success but exited with {ExitCode}", command, process.ExitCode);
        }

        return OperationResult<CliEnvelopeDto<TData>>.Success(envelope);
    }

    private CliEnvelopeDto<TData>? TryParse<TData>(string standardOutput, JsonTypeInfo<CliEnvelopeDto<TData>> typeInfo, string command)
    {
        if (string.IsNullOrWhiteSpace(standardOutput))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize(standardOutput, typeInfo);
        }
        catch (JsonException exception)
        {
            _logger.LogWarning(exception, "Could not read the JSON output of unity {Command}", command);
            return null;
        }
    }
}
