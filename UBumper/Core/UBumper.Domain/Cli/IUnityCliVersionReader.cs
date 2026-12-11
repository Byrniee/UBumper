using UBumper.Domain.Results;

namespace UBumper.Domain.Cli;

/// <summary>
/// Reads the version of the installed <c>unity</c> CLI.
/// </summary>
public interface IUnityCliVersionReader
{
    /// <summary>
    /// Runs <c>unity --version</c>.
    /// </summary>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>The CLI's version, <see cref="ErrorKind.CliNotFound"/> when it is not installed, or another
    /// failure when it could not be run or its output could not be read.</returns>
    Task<OperationResult<Version>> GetVersionAsync(CancellationToken cancellationToken);
}
