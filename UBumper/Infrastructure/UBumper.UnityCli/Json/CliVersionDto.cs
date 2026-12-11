namespace UBumper.UnityCli.Json;

/// <summary>
/// The <c>data</c> of <c>unity --version --json</c>.
/// </summary>
internal sealed class CliVersionDto
{
    /// <summary>
    /// Gets the CLI's version, such as <c>1.3.0</c>.
    /// </summary>
    public string? Version { get; init; }

    /// <summary>
    /// Gets the release channel, such as <c>stable</c>.
    /// </summary>
    public string? Channel { get; init; }
}
