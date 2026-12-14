using UBumper.Abstractions.Updates.ListHiddenUpdates;
using UBumper.Domain.Updates;

namespace UBumper.Application.Mapping;

/// <summary>
/// Maps <see cref="UpdateState"/> to the list of hidden updates.
/// </summary>
internal static class UpdateStateMapping
{
    /// <summary>
    /// Maps the skips, newest version first, and the snoozes still running at <paramref name="now"/>: the timed ones,
    /// soonest to end first, then those waiting for a project to be opened, newest version first.
    /// </summary>
    /// <param name="state">The state.</param>
    /// <param name="now">The current time.</param>
    /// <returns>The response.</returns>
    public static ListHiddenUpdatesResponse MapToListHiddenUpdatesResponse(this UpdateState state, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(state);
        return new ListHiddenUpdatesResponse(
            state.SkippedVersions.OrderDescending().ToList(),
            state.Snoozes
                .Where(snooze => snooze.Value > now)
                .OrderBy(snooze => snooze.Value)
                .ThenByDescending(snooze => snooze.Key)
                .Select(snooze => new SnoozedUpdate(snooze.Key, snooze.Value))
                .Concat(state.SnoozesUntilOpened.Keys.OrderDescending().Select(version => new SnoozedUpdate(version, null)))
                .ToList())
        {
            PinnedProjects = state.PinnedProjects.Order(StringComparer.Ordinal).ToList(),
        };
    }
}
