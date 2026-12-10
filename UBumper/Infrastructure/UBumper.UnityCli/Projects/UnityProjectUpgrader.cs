using System.Globalization;
using UBumper.Domain.Projects;
using UBumper.Domain.Results;
using UBumper.Domain.Versions;
using UBumper.UnityCli.Process;

namespace UBumper.UnityCli.Projects;

/// <summary>
/// Performs a full project upgrade with <c>unity run &lt;path&gt; --editor-version &lt;v&gt;</c>, which opens the
/// project in batch mode in the target editor, lets it upgrade the project, and blocks until it quits.
/// See <c>docs/cli-notes.md</c> for why this command was chosen over <c>unity open</c> and
/// <c>unity projects upgrade</c>.
/// </summary>
internal sealed class UnityProjectUpgrader : IProjectUpgrader
{
    // The CLI kills the editor itself shortly before U-Bumper would kill the CLI.
    private static readonly TimeSpan EditorTimeout = CliTimeouts.ProjectUpgrade - TimeSpan.FromMinutes(1);

    private readonly UnityCliClient _client;

    /// <summary>
    /// Initializes a new instance of the <see cref="UnityProjectUpgrader"/> class.
    /// </summary>
    /// <param name="client">Runs CLI commands.</param>
    public UnityProjectUpgrader(UnityCliClient client)
    {
        _client = client;
    }

    /// <inheritdoc />
    public Task<OperationResult> UpgradeAsync(string projectPath, EditorVersion targetVersion, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(projectPath);
        ArgumentNullException.ThrowIfNull(targetVersion);

        string[] arguments =
        [
            "run",
            projectPath,
            "--editor-version",
            targetVersion.ToString(),
            "--timeout",
            ((int)EditorTimeout.TotalSeconds).ToString(CultureInfo.InvariantCulture),
            "--no-tail",
        ];
        return _client.ExecuteAsync(arguments, CliTimeouts.ProjectUpgrade, cancellationToken);
    }
}
