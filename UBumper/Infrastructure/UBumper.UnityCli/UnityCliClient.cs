using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Microsoft.Extensions.Logging;
using UBumper.Domain.Editors;
using UBumper.Domain.Results;
using UBumper.UnityCli.Json;
using UBumper.UnityCli.Mapping;
using UBumper.UnityCli.Process;
using UBumper.UnityCli.Streaming;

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

    /// <summary>
    /// Runs a command as an administrator, which asks the user to approve it (Windows only). Its output cannot be
    /// read, so the exit code alone decides the outcome.
    /// </summary>
    /// <param name="commandArguments">The command and its own arguments.</param>
    /// <param name="timeout">How long to wait for the command.</param>
    /// <param name="cancellationToken">Stops waiting for the command.</param>
    /// <returns>Success, or the failure.</returns>
    public async Task<OperationResult> ExecuteElevatedAsync(IReadOnlyList<string> commandArguments, TimeSpan timeout, CancellationToken cancellationToken)
    {
        OperationResult<int> run = await _runner.RunElevatedAsync(commandArguments, timeout, cancellationToken).ConfigureAwait(false);
        if (!run.IsSuccess)
        {
            return OperationResult.Failure(run.Error);
        }

        if (run.Value == CliExitCode.Success)
        {
            return OperationResult.Success();
        }

        string command = Describe(commandArguments);
        OperationError error = ((CliErrorDto?)null).MapToOperationError(run.Value, command);
        return OperationResult.Failure(error with { Message = $"unity {command} failed as administrator with exit code {run.Value}." });
    }

    /// <summary>
    /// Runs a long command with NDJSON output, reporting its progress frames as they arrive and reading its final
    /// <c>result</c> frame as the outcome.
    /// </summary>
    /// <param name="commandArguments">The command and its own arguments.</param>
    /// <param name="progress">Receives the progress frames, if given.</param>
    /// <param name="timeout">How long the command may run.</param>
    /// <param name="cancellationToken">Cancels the command and stops the CLI.</param>
    /// <returns>Success, or the failure.</returns>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    public async Task<OperationResult> ExecuteStreamingAsync(
        IReadOnlyList<string> commandArguments,
        IProgress<InstallProgress>? progress,
        TimeSpan timeout,
        CancellationToken cancellationToken)
    {
        NdjsonFrameDto? result = null;
        InstallProgressReader reader = new();
        void OnLine(string line)
        {
            if (!NdjsonLineParser.TryParse(line, out NdjsonFrameDto? frame))
            {
                return;
            }

            if (frame.Type == NdjsonFrameDto.ProgressType)
            {
                if (reader.Read(frame) is InstallProgress report)
                {
                    progress?.Report(report);
                }
            }
            else if (frame.Type == NdjsonFrameDto.ResultType)
            {
                result = frame;
            }
        }

        OperationResult<CliProcessResult> run = await _runner.RunStreamingAsync(commandArguments, OnLine, timeout, cancellationToken).ConfigureAwait(false);
        if (!run.IsSuccess)
        {
            return OperationResult.Failure(run.Error);
        }

        string command = Describe(commandArguments);

        // Read through Volatile so the compiler sees the value the callback set.
        NdjsonFrameDto? resultFrame = Volatile.Read(ref result);
        OperationError? error = resultFrame is null
            ? ReadMissingEnvelope(run.Value, command)
            : ReadEnvelope(resultFrame.Success, resultFrame.Errors, run.Value, command);
        return error is null ? OperationResult.Success() : OperationResult.Failure(error);
    }

    private static string Describe(IReadOnlyList<string> commandArguments)
    {
        return string.Join(' ', commandArguments.TakeWhile(argument => !argument.StartsWith('-')));
    }

    private static OperationError ReadMissingEnvelope(CliProcessResult process, string command)
    {
        // Stdout should always hold a complete envelope, even on failure. Without one, the exit code is all there is.
        if (process.ExitCode != CliExitCode.Success)
        {
            string detail = string.IsNullOrWhiteSpace(process.StandardError) ? $"exit code {process.ExitCode}" : process.StandardError.Trim();
            return ((CliErrorDto?)null).MapToOperationError(process.ExitCode, command) with { Message = $"unity {command} failed: {detail}" };
        }

        return new OperationError(ErrorKind.InvalidOutput, $"unity {command} returned output that is not a JSON envelope.");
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
        OperationError? error = envelope is null
            ? ReadMissingEnvelope(process, command)
            : ReadEnvelope(envelope.Success, envelope.Errors, process, command);
        return error is null
            ? OperationResult<CliEnvelopeDto<TData>>.Success(envelope!)
            : OperationResult<CliEnvelopeDto<TData>>.Failure(error);
    }

    private OperationError? ReadEnvelope(bool success, IReadOnlyList<CliErrorDto>? errors, CliProcessResult process, string command)
    {
        if (!success)
        {
            CliErrorDto? error = errors is { Count: > 0 } ? errors[0] : null;
            int exitCode = process.ExitCode == CliExitCode.Success ? CliExitCode.CommandFailed : process.ExitCode;
            return error.MapToOperationError(exitCode, command);
        }

        if (process.ExitCode != CliExitCode.Success)
        {
            // Seen once (exit 255 with success: true) when the reader closed the pipe early. The envelope is
            // complete, so it is trusted.
            _logger.LogWarning("unity {Command} reported success but exited with {ExitCode}", command, process.ExitCode);
        }

        return null;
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
