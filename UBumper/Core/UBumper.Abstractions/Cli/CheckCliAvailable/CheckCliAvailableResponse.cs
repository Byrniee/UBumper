namespace UBumper.Abstractions.Cli.CheckCliAvailable;

/// <summary>
/// Whether the Unity CLI can be used.
/// </summary>
/// <param name="Availability">Whether it is installed and recent enough.</param>
/// <param name="Version">The installed version, or <see langword="null"/> when it was not found.</param>
/// <param name="MinimumVersion">The oldest version U-Bumper supports.</param>
public sealed record CheckCliAvailableResponse(CliAvailability Availability, Version? Version, Version MinimumVersion)
{
    /// <summary>
    /// Gets a value indicating whether the CLI can be used.
    /// </summary>
    public bool IsAvailable => Availability == CliAvailability.Available;
}
