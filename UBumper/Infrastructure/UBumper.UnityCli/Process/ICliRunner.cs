using UBumper.Domain.Results;

namespace UBumper.UnityCli.Process;

/// <summary>
/// Runs the <c>unity</c> CLI and collects its output.
/// </summary>
internal interface ICliRunner
{
    /// <summary>
    /// Runs one <c>unity</c> command. The machine-output flags are added for the caller.
    /// </summary>
    /// <param name="commandArguments">The command and its own arguments, such as <c>editors info 6000.3.27f2</c>.</param>
    /// <param name="timeout">How long to let the process run before killing it.</param>
    /// <param name="cancellationToken">Cancels the run and kills the process.</param>
    /// <returns>The finished process, or <see cref="ErrorKind.CliNotFound"/> or <see cref="ErrorKind.Timeout"/>.</returns>
    Task<OperationResult<CliProcessResult>> RunAsync(IReadOnlyList<string> commandArguments, TimeSpan timeout, CancellationToken cancellationToken);

    /// <summary>
    /// Runs one long <c>unity</c> command with NDJSON output, passing each line of standard output on as it
    /// arrives. The streaming flags are added for the caller.
    /// </summary>
    /// <param name="commandArguments">The command and its own arguments, such as <c>editors upgrade 6000.3.27f2 --yes</c>.</param>
    /// <param name="onOutputLine">Called with each line of standard output, on a background thread, one line at a time.</param>
    /// <param name="timeout">How long to let the process run before killing it.</param>
    /// <param name="cancellationToken">Cancels the run and kills the process.</param>
    /// <returns>The finished process (its standard output holds every line), or <see cref="ErrorKind.CliNotFound"/> or <see cref="ErrorKind.Timeout"/>.</returns>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    Task<OperationResult<CliProcessResult>> RunStreamingAsync(
        IReadOnlyList<string> commandArguments,
        Action<string> onOutputLine,
        TimeSpan timeout,
        CancellationToken cancellationToken);

    /// <summary>
    /// Runs one <c>unity</c> command as an administrator, which asks the user to approve it. Only Windows can do
    /// this (through UAC); its output cannot be read, so only the exit code comes back. The global flags are added
    /// for the caller.
    /// </summary>
    /// <param name="commandArguments">The command and its own arguments, such as <c>uninstall 6000.3.27f2 --yes</c>.</param>
    /// <param name="timeout">How long to wait for the process.</param>
    /// <param name="cancellationToken">Stops waiting for the process.</param>
    /// <returns>
    /// The exit code; <see cref="ErrorKind.Cancelled"/> when the user declined; <see cref="ErrorKind.ElevationRequired"/>
    /// when this operating system cannot elevate a run; or <see cref="ErrorKind.CliNotFound"/> or <see cref="ErrorKind.Timeout"/>.
    /// </returns>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    Task<OperationResult<int>> RunElevatedAsync(IReadOnlyList<string> commandArguments, TimeSpan timeout, CancellationToken cancellationToken);
}
