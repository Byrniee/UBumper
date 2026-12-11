using UBumper.Abstractions.Cli.CheckCliAvailable;

namespace UBumper.Desktop.Mapping;

/// <summary>
/// Maps <see cref="CheckCliAvailableResponse"/> to the Settings window's Unity CLI line.
/// </summary>
internal static class CheckCliAvailableResponseMapping
{
    /// <summary>
    /// Maps the CLI's availability to a status line.
    /// </summary>
    /// <param name="response">What was found.</param>
    /// <returns>The status line, such as <c>1.4.0 (ready)</c>.</returns>
    public static string MapToCliStatusText(this CheckCliAvailableResponse response)
    {
        ArgumentNullException.ThrowIfNull(response);
        return response.Availability switch
        {
            CliAvailability.Available => $"{response.Version} (ready)",
            CliAvailability.TooOld => $"{response.Version} is too old: U-Bumper needs {response.MinimumVersion} or later",
            _ => "Not found: install the Unity CLI to use U-Bumper",
        };
    }
}
