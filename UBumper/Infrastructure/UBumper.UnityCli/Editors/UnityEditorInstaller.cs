using Microsoft.Extensions.Logging;
using UBumper.Domain.Editors;
using UBumper.Domain.Results;
using UBumper.Domain.Versions;
using UBumper.UnityCli.Process;

namespace UBumper.UnityCli.Editors;

/// <summary>
/// Installs and removes editors through the <c>unity</c> CLI.
/// </summary>
internal sealed class UnityEditorInstaller : IEditorInstaller
{
    private readonly UnityCliClient _client;
    private readonly ILogger<UnityEditorInstaller> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="UnityEditorInstaller"/> class.
    /// </summary>
    /// <param name="client">Runs CLI commands.</param>
    /// <param name="logger">The logger.</param>
    public UnityEditorInstaller(UnityCliClient client, ILogger<UnityEditorInstaller> logger)
    {
        _client = client;
        _logger = logger;
    }

    /// <inheritdoc />
    public Task<OperationResult> InstallLatestPatchAsync(
        EditorVersion installedVersion,
        bool acceptLicences,
        IProgress<InstallProgress>? progress,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(installedVersion);

        // --replace is deliberately not passed: the old editor is removed separately, and only once no
        // registered project uses it.
        List<string> arguments = ["editors", "upgrade", installedVersion.ToString(), "--yes"];
        return InstallCoreAsync(arguments, acceptLicences, progress, cancellationToken);
    }

    /// <inheritdoc />
    public Task<OperationResult> InstallAsync(
        EditorVersion version,
        bool acceptLicences,
        IProgress<InstallProgress>? progress,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(version);

        List<string> arguments = ["install", version.ToString(), "--yes"];
        return InstallCoreAsync(arguments, acceptLicences, progress, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<OperationResult> UninstallAsync(EditorVersion version, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(version);

        List<string> arguments = ["uninstall", version.ToString(), "--yes"];
        OperationResult result = await _client.ExecuteAsync(arguments, CliTimeouts.Uninstall, cancellationToken).ConfigureAwait(false);
        if (result.IsSuccess || result.Error.Kind != ErrorKind.ElevationRequired)
        {
            return result;
        }

        // Editors the Hub installed under Program Files can only be deleted by an administrator, and the CLI will
        // not ask for that in a non-interactive run. Run it again as administrator, which asks the user.
        _logger.LogInformation("Uninstalling Unity {Version} needs administrator rights ({Code}); asking for them", version, result.Error.Code);
        OperationResult elevated = await _client.ExecuteElevatedAsync(arguments, CliTimeouts.Uninstall, cancellationToken).ConfigureAwait(false);
        if (elevated.IsSuccess)
        {
            return elevated;
        }

        return elevated.Error.Kind switch
        {
            ErrorKind.Cancelled => OperationResult.Failure(ErrorKind.ElevationRequired, "it needs administrator rights, and the prompt was declined."),
            ErrorKind.ElevationRequired => OperationResult.Failure(
                ErrorKind.ElevationRequired,
                $"it needs administrator rights. Run \"unity uninstall {version}\" in a terminal to remove it."),
            _ => elevated,
        };
    }

    private Task<OperationResult> InstallCoreAsync(
        List<string> arguments,
        bool acceptLicences,
        IProgress<InstallProgress>? progress,
        CancellationToken cancellationToken)
    {
        // Licence terms are the user's to accept: the flag is only passed once they have.
        if (acceptLicences)
        {
            arguments.Add("--accept-eula");
        }

        return _client.ExecuteStreamingAsync(arguments, progress, CliTimeouts.Install, cancellationToken);
    }
}
