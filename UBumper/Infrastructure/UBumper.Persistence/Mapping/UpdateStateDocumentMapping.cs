using UBumper.Domain.AppReleases;
using UBumper.Domain.Updates;
using UBumper.Domain.Versions;
using UBumper.Persistence.Json;

namespace UBumper.Persistence.Mapping;

/// <summary>
/// Maps <see cref="UpdateStateDocument"/> to <see cref="UpdateState"/>.
/// </summary>
internal static class UpdateStateDocumentMapping
{
    /// <summary>
    /// Maps stored state. Versions, snoozes and lines that cannot be parsed are dropped.
    /// </summary>
    /// <param name="document">The stored state.</param>
    /// <returns>The state.</returns>
    public static UpdateState MapToUpdateState(this UpdateStateDocument document)
    {
        List<EditorVersion> skipped = [];
        foreach (string text in document.SkippedVersions ?? [])
        {
            if (EditorVersion.TryParse(text, out EditorVersion? version))
            {
                skipped.Add(version);
            }
        }

        Dictionary<EditorVersion, DateTimeOffset> snoozes = [];
        foreach (SnoozeDocument snooze in document.Snoozes ?? [])
        {
            if (snooze is not null && EditorVersion.TryParse(snooze.Version, out EditorVersion? version) && snooze.Until is DateTimeOffset until)
            {
                snoozes[version] = until;
            }
        }

        Dictionary<EditorVersion, DateTimeOffset> untilOpened = [];
        foreach (SnoozeUntilOpenedDocument snooze in document.SnoozesUntilOpened ?? [])
        {
            if (snooze is not null && EditorVersion.TryParse(snooze.Version, out EditorVersion? version) && snooze.SnoozedAt is DateTimeOffset snoozedAt)
            {
                untilOpened[version] = snoozedAt;
            }
        }

        List<ReleaseLine> notified = [];
        foreach (string text in document.NotifiedMinorReleases ?? [])
        {
            if (ReleaseLine.TryParse(text, out ReleaseLine line))
            {
                notified.Add(line);
            }
        }

        List<string> pinned = (document.PinnedProjects ?? []).Where(path => !string.IsNullOrWhiteSpace(path)).ToList();
        UpdateState state = new(skipped, snoozes, notified, pinned, untilOpened);
        return AppVersion.TryParse(document.NotifiedAppRelease, out AppVersion? appRelease)
            ? state.WithNotifiedAppRelease(appRelease)
            : state;
    }
}
