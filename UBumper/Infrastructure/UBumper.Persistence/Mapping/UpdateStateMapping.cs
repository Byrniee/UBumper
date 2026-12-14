using UBumper.Domain.Updates;
using UBumper.Persistence.Json;

namespace UBumper.Persistence.Mapping;

/// <summary>
/// Maps <see cref="UpdateState"/> to <see cref="UpdateStateDocument"/>.
/// </summary>
internal static class UpdateStateMapping
{
    /// <summary>
    /// Maps state for storing, sorted so the file is stable from one save to the next.
    /// </summary>
    /// <param name="state">The state.</param>
    /// <returns>The document to store.</returns>
    public static UpdateStateDocument MapToUpdateStateDocument(this UpdateState state)
    {
        return new UpdateStateDocument
        {
            SkippedVersions = state.SkippedVersions.Order().Select(version => version.ToString()).ToList(),
            Snoozes = state.Snoozes
                .OrderBy(snooze => snooze.Key)
                .Select(snooze => new SnoozeDocument { Version = snooze.Key.ToString(), Until = snooze.Value })
                .ToList(),
            SnoozesUntilOpened = state.SnoozesUntilOpened
                .OrderBy(snooze => snooze.Key)
                .Select(snooze => new SnoozeUntilOpenedDocument { Version = snooze.Key.ToString(), SnoozedAt = snooze.Value })
                .ToList(),
            NotifiedMinorReleases = state.NotifiedMinorReleases.Order().Select(line => line.ToString()).ToList(),
            NotifiedAppRelease = state.NotifiedAppRelease?.ToString(),
            PinnedProjects = state.PinnedProjects.Order(StringComparer.Ordinal).ToList(),
        };
    }
}
