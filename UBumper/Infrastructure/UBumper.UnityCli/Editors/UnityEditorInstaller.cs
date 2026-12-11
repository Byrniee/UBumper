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

    /// <summary>
    /// Initializes a new instance of the <see cref="UnityEditorInstaller"/> class.
    /// </summary>
    /// <param name="client">Runs CLI commands.</param>
    public UnityEditorInstaller(UnityCliClient client)
    {
        _client = client;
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
    public Task<OperationResult> UninstallAsync(EditorVersion version, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(version);

        return _client.ExecuteAsync(["uninstall", version.ToString(), "--yes"], CliTimeouts.Uninstall, cancellationToken);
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
