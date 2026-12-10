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
}
