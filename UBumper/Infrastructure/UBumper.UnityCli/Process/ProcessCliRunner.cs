using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using Microsoft.Extensions.Logging;
using UBumper.Domain.Results;

namespace UBumper.UnityCli.Process;

/// <summary>
/// Runs the <c>unity</c> CLI as a child process. Standard input is closed at once and the CLI's
/// non-interactive switches are set, so a command that would prompt fails instead of waiting.
/// </summary>
internal sealed class ProcessCliRunner : ICliRunner
{
    private static readonly TimeSpan DrainTimeout = TimeSpan.FromSeconds(5);

    private readonly IUnityExecutableLocator _locator;
    private readonly ILogger<ProcessCliRunner> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="ProcessCliRunner"/> class.
    /// </summary>
    /// <param name="locator">Finds the <c>unity</c> executable.</param>
    /// <param name="logger">The logger.</param>
    public ProcessCliRunner(IUnityExecutableLocator locator, ILogger<ProcessCliRunner> logger)
    {
        _locator = locator;
        _logger = logger;
    }

    /// <inheritdoc />
    public Task<OperationResult<CliProcessResult>> RunAsync(IReadOnlyList<string> commandArguments, TimeSpan timeout, CancellationToken cancellationToken)
    {
        return RunCoreAsync(
            commandArguments,
            CliArguments.GlobalFlags,
            reader => reader.ReadToEndAsync(CancellationToken.None),
            timeout,
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<OperationResult<CliProcessResult>> RunStreamingAsync(
        IReadOnlyList<string> commandArguments,
        Action<string> onOutputLine,
        TimeSpan timeout,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(onOutputLine);

        return RunCoreAsync(
            commandArguments,
            CliArguments.StreamingFlags,
            reader => ReadLinesAsync(reader, onOutputLine),
            timeout,
            cancellationToken);
    }

    private static async Task<string> ReadLinesAsync(StreamReader reader, Action<string> onOutputLine)
    {
        StringBuilder all = new();
        while (await reader.ReadLineAsync(CancellationToken.None).ConfigureAwait(false) is string line)
        {
            all.AppendLine(line);
            onOutputLine(line);
        }

        return all.ToString();
    }

    private static ProcessStartInfo CreateStartInfo(string executable, IReadOnlyList<string> arguments)
    {
        ProcessStartInfo startInfo = new(executable)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };

        foreach (string argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        // The environment forms of the global flags, in case a flag is ever dropped from a command.
        startInfo.Environment["UNITY_NON_INTERACTIVE"] = "1";
        startInfo.Environment["UNITY_NO_PAGER"] = "1";
        startInfo.Environment["UNITY_NO_BANNER"] = "1";
        return startInfo;
    }

    private static async Task DrainAsync(Task<string> standardOutput, Task<string> standardError)
    {
        try
        {
            await Task.WhenAll(standardOutput, standardError).WaitAsync(DrainTimeout).ConfigureAwait(false);
        }
        catch (TimeoutException)
        {
            // A grandchild still holds the pipes open; its output is not needed.
        }
        catch (IOException)
        {
            // The pipes broke when the process was killed.
        }
    }

    private async Task<OperationResult<CliProcessResult>> RunCoreAsync(
        IReadOnlyList<string> commandArguments,
        IReadOnlyList<string> globalFlags,
        Func<StreamReader, Task<string>> readStandardOutput,
        TimeSpan timeout,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        string? executable = _locator.Locate();
        if (executable is null)
        {
            return OperationResult<CliProcessResult>.Failure(ErrorKind.CliNotFound, "The Unity CLI (unity) was not found. Install or update Unity Hub, which ships it.");
        }

        IReadOnlyList<string> arguments = CliArguments.Build(commandArguments, globalFlags);
        ProcessStartInfo startInfo = CreateStartInfo(executable, arguments);

        using System.Diagnostics.Process process = new() { StartInfo = startInfo };
        try
        {
            process.Start();
        }
        catch (Win32Exception exception)
        {
            return OperationResult<CliProcessResult>.Failure(ErrorKind.CliNotFound, $"The Unity CLI could not be started from {executable}: {exception.Message}");
        }

        _logger.LogDebug("Started unity {Arguments} (pid {ProcessId})", string.Join(' ', commandArguments), process.Id);

        // Nothing is ever typed into the CLI: an immediate end of input makes any prompt fail.
        process.StandardInput.Close();

        Task<string> standardOutput = readStandardOutput(process.StandardOutput);
        Task<string> standardError = process.StandardError.ReadToEndAsync(CancellationToken.None);

        using CancellationTokenSource timeoutSource = new(timeout);
        using CancellationTokenSource linkedSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutSource.Token);
        try
        {
            await process.WaitForExitAsync(linkedSource.Token).ConfigureAwait(false);
            await Task.WhenAll(standardOutput, standardError).WaitAsync(linkedSource.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            Kill(process);
            await DrainAsync(standardOutput, standardError).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();

            _logger.LogWarning("unity {Arguments} timed out after {Timeout} and was stopped", string.Join(' ', commandArguments), timeout);
            return OperationResult<CliProcessResult>.Failure(ErrorKind.Timeout, $"The Unity CLI did not finish within {timeout}.");
        }

        CliProcessResult result = new(process.ExitCode, await standardOutput.ConfigureAwait(false), await standardError.ConfigureAwait(false));
        _logger.LogDebug("unity {Arguments} exited with {ExitCode}", string.Join(' ', commandArguments), result.ExitCode);
        return OperationResult<CliProcessResult>.Success(result);
    }

    private void Kill(System.Diagnostics.Process process)
    {
        try
        {
            process.Kill(entireProcessTree: true);
        }
        catch (InvalidOperationException)
        {
            // It has already exited.
        }
        catch (Win32Exception exception)
        {
            _logger.LogWarning(exception, "Could not stop unity (pid {ProcessId})", process.Id);
        }
    }
}
