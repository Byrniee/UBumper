using System.Globalization;
using UBumper.Desktop.ViewModels.Settings;

namespace UBumper.Desktop.Mapping;

/// <summary>
/// Maps a poll interval (<see cref="TimeSpan"/>) to its choice in the Settings window.
/// </summary>
internal static class TimeSpanMapping
{
    /// <summary>
    /// Maps a poll interval to a choice labelled like <c>Every 6 hours</c>, <c>Every day</c> or
    /// <c>Every 1 h 30 min</c>.
    /// </summary>
    /// <param name="interval">The interval.</param>
    /// <returns>The choice.</returns>
    public static PollIntervalOption MapToPollIntervalOption(this TimeSpan interval)
    {
        string label;
        if (interval.Ticks % TimeSpan.TicksPerDay == 0)
        {
            int days = (int)interval.TotalDays;
            label = days == 1 ? "Every day" : string.Create(CultureInfo.InvariantCulture, $"Every {days} days");
        }
        else if (interval.Ticks % TimeSpan.TicksPerHour == 0)
        {
            int hours = (int)interval.TotalHours;
            label = hours == 1 ? "Every hour" : string.Create(CultureInfo.InvariantCulture, $"Every {hours} hours");
        }
        else
        {
            label = string.Create(CultureInfo.InvariantCulture, $"Every {(int)interval.TotalHours} h {interval.Minutes} min");
        }

        return new PollIntervalOption(interval, label);
    }
}
