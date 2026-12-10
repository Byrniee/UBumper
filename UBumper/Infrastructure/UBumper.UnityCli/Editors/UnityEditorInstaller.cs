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
    public Task<OperationResult> InstallLatestPatchAsync(EditorVersion installedVersion, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(installedVersion);

        // --replace is deliberately not passed: the old editor is removed separately, and only once no
        // registered project uses it.
        return _client.ExecuteAsync(["editors", "upgrade", installedVersion.ToString(), "--yes"], CliTimeouts.Install, cancellationToken);
    }

    /// <inheritdoc />
    public Task<OperationResult> UninstallAsync(EditorVersion version, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(version);

        return _client.ExecuteAsync(["uninstall", version.ToString(), "--yes"], CliTimeouts.Uninstall, cancellationToken);
    }
}
