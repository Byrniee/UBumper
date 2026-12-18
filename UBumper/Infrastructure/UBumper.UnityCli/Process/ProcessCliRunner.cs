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

    /// <inheritdoc />
    public async Task<OperationResult<int>> RunElevatedAsync(IReadOnlyList<string> commandArguments, TimeSpan timeout, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!OperatingSystem.IsWindows())
        {
            // macOS and Linux need a terminal for sudo, which a tray app does not have.
            return OperationResult<int>.Failure(ErrorKind.ElevationRequired, "Administrator rights are needed, and U-Bumper can only ask for them on Windows.");
        }

        string? executable = _locator.Locate();
        if (executable is null)
        {
            return OperationResult<int>.Failure(ErrorKind.CliNotFound, "The Unity CLI (unity) was not found. Install or update Unity Hub, which ships it.");
        }

        // The shell has to start the process for the "runas" verb to raise the UAC prompt, so nothing can be
        // redirected and the environment cannot be set: the flags carry the non-interactive switches instead.
        ProcessStartInfo startInfo = new(executable)
        {
            UseShellExecute = true,
            Verb = "runas",
            WindowStyle = ProcessWindowStyle.Hidden,
        };

        foreach (string argument in CliArguments.Build(commandArguments, CliArguments.GlobalFlags))
        {
            startInfo.ArgumentList.Add(argument);
        }

        using System.Diagnostics.Process? process = StartElevated(startInfo, executable, out OperationError? error);
        if (process is null)
        {
            return OperationResult<int>.Failure(error!);
        }

        _logger.LogInformation("Started unity {Arguments} as administrator (pid {ProcessId})", string.Join(' ', commandArguments), process.Id);

        using CancellationTokenSource timeoutSource = new(timeout);
        using CancellationTokenSource linkedSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutSource.Token);
        try
        {
            await process.WaitForExitAsync(linkedSource.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // An elevated process cannot be stopped from here, so it is left to finish on its own.
            cancellationToken.ThrowIfCancellationRequested();
            _logger.LogWarning("unity {Arguments} as administrator did not finish within {Timeout}", string.Join(' ', commandArguments), timeout);
            return OperationResult<int>.Failure(ErrorKind.Timeout, $"The Unity CLI did not finish within {timeout}.");
        }

        _logger.LogInformation("unity {Arguments} as administrator exited with {ExitCode}", string.Join(' ', commandArguments), process.ExitCode);
        return OperationResult<int>.Success(process.ExitCode);
    }

    private static System.Diagnostics.Process? StartElevated(ProcessStartInfo startInfo, string executable, out OperationError? error)
    {
        // ERROR_CANCELLED: the user chose No at the UAC prompt.
        const int Declined = 1223;
        try
        {
            error = null;
            return System.Diagnostics.Process.Start(startInfo)
                ?? throw new InvalidOperationException("The shell started no process.");
        }
        catch (Win32Exception exception) when (exception.NativeErrorCode == Declined)
        {
            error = new OperationError(ErrorKind.Cancelled, "The administrator prompt was declined.");
        }
        catch (Win32Exception exception)
        {
            error = new OperationError(ErrorKind.CliNotFound, $"The Unity CLI could not be started as administrator from {executable}: {exception.Message}");
        }
        catch (InvalidOperationException exception)
        {
            error = new OperationError(ErrorKind.Failed, $"The Unity CLI could not be started as administrator: {exception.Message}");
        }

        return null;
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
