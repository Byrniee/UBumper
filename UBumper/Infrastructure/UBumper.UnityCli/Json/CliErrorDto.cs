namespace UBumper.UnityCli.Json;

/// <summary>
/// One entry of the envelope's <c>errors</c> array.
/// </summary>
internal sealed class CliErrorDto
{
    /// <summary>
    /// Gets the stable error code, such as <c>RELEASE_NOT_FOUND</c>.
    /// </summary>
    public string? Code { get; init; }

    /// <summary>
    /// Gets the localized message.
    /// </summary>
    public string? Message { get; init; }
}
