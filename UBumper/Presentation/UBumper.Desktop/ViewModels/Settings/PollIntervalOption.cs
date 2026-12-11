namespace UBumper.Desktop.ViewModels.Settings;

/// <summary>
/// One choice in the Settings window's "Check for updates" list.
/// </summary>
/// <param name="Interval">How often to check.</param>
/// <param name="Label">The text shown, such as <c>Every 6 hours</c>.</param>
internal sealed record PollIntervalOption(TimeSpan Interval, string Label);
