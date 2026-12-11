using System.Globalization;
using UBumper.Abstractions.Updates.ListHiddenUpdates;
using UBumper.Desktop.ViewModels.Settings;

namespace UBumper.Desktop.Mapping;

/// <summary>
/// Maps <see cref="ListHiddenUpdatesResponse"/> to the Settings window's "Skipped and snoozed" list.
/// </summary>
internal static class ListHiddenUpdatesResponseMapping
{
    /// <summary>
    /// Maps the snoozes, then the skipped versions, to list entries. Snooze end times are shown in local time.
    /// </summary>
    /// <param name="response">The skipped and snoozed versions.</param>
    /// <param name="localTimeZone">The time zone the times are shown in.</param>
    /// <returns>The list entries.</returns>
    public static List<HiddenUpdateViewModel> MapToHiddenUpdateViewModels(this ListHiddenUpdatesResponse response, TimeZoneInfo localTimeZone)
    {
        ArgumentNullException.ThrowIfNull(response);
        ArgumentNullException.ThrowIfNull(localTimeZone);

        List<HiddenUpdateViewModel> entries = [];
        foreach (SnoozedUpdate snooze in response.Snoozes)
        {
            string until = TimeZoneInfo.ConvertTime(snooze.Until, localTimeZone).ToString("ddd d MMM HH:mm", CultureInfo.InvariantCulture);
            entries.Add(new HiddenUpdateViewModel(snooze.Version, IsSnoozed: true, $"Snoozed until {until}"));
        }

        entries.AddRange(response.SkippedVersions.Select(version => new HiddenUpdateViewModel(version, IsSnoozed: false, "Skipped")));
        return entries;
    }
}
