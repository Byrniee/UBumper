using UBumper.Domain.AppReleases;
using UBumper.Domain.Versions;

namespace UBumper.Domain.Updates;

/// <summary>
/// What the user has done with past update notifications: versions skipped, versions snoozed for a time or until a
/// project is opened, minor releases
/// already announced, and projects pinned to their editor. Instances are immutable; the <c>With…</c> methods return changed copies.
/// </summary>
public sealed record UpdateState
{
    /// <summary>
    /// Initializes a new instance of the <see cref="UpdateState"/> class.
    /// </summary>
    /// <param name="skippedVersions">Patch versions the user chose to skip.</param>
    /// <param name="snoozes">Patch versions the user snoozed, with the time until which each is snoozed.</param>
    /// <param name="notifiedMinorReleases">Minor release lines the user has already been told about.</param>
    /// <param name="pinnedProjects">Folders of the projects the user pinned to their editor; none when omitted.</param>
    /// <param name="snoozesUntilOpened">Patch versions snoozed until a project on their release line is opened, with
    /// the time each was snoozed; none when omitted.</param>
    public UpdateState(
        IEnumerable<EditorVersion> skippedVersions,
        IEnumerable<KeyValuePair<EditorVersion, DateTimeOffset>> snoozes,
        IEnumerable<ReleaseLine> notifiedMinorReleases,
        IEnumerable<string>? pinnedProjects = null,
        IEnumerable<KeyValuePair<EditorVersion, DateTimeOffset>>? snoozesUntilOpened = null)
    {
        ArgumentNullException.ThrowIfNull(skippedVersions);
        ArgumentNullException.ThrowIfNull(snoozes);
        ArgumentNullException.ThrowIfNull(notifiedMinorReleases);

        SkippedVersions = new HashSet<EditorVersion>(skippedVersions);
        Snoozes = new Dictionary<EditorVersion, DateTimeOffset>(snoozes);
        NotifiedMinorReleases = new HashSet<ReleaseLine>(notifiedMinorReleases);
        PinnedProjects = new HashSet<string>(pinnedProjects ?? [], StringComparer.Ordinal);
        SnoozesUntilOpened = new Dictionary<EditorVersion, DateTimeOffset>(snoozesUntilOpened ?? []);
    }

    /// <summary>
    /// Gets the state before the user has done anything.
    /// </summary>
    public static UpdateState Empty { get; } = new([], [], []);

    /// <summary>
    /// Gets the patch versions the user chose to skip.
    /// </summary>
    public IReadOnlySet<EditorVersion> SkippedVersions { get; }

    /// <summary>
    /// Gets the patch versions the user snoozed, with the time until which each is snoozed.
    /// </summary>
    public IReadOnlyDictionary<EditorVersion, DateTimeOffset> Snoozes { get; }

    /// <summary>
    /// Gets the patch versions snoozed until a project on their release line is opened, with the time each was
    /// snoozed. Such a snooze hides every patch of its line, so a newer patch stays hidden too.
    /// </summary>
    public IReadOnlyDictionary<EditorVersion, DateTimeOffset> SnoozesUntilOpened { get; }

    /// <summary>
    /// Gets the minor release lines the user has already been told about.
    /// </summary>
    public IReadOnlySet<ReleaseLine> NotifiedMinorReleases { get; }

    /// <summary>
    /// Gets the folders of the projects pinned to their editor. A pinned project is never offered a patch.
    /// </summary>
    public IReadOnlySet<string> PinnedProjects { get; }

    /// <summary>
    /// Gets the newest release of U-Bumper the user has been shown a notification about, if any.
    /// </summary>
    public AppVersion? NotifiedAppRelease { get; private init; }

    /// <summary>
    /// Returns a copy with a release of U-Bumper recorded as announced.
    /// </summary>
    /// <param name="version">The release's version.</param>
    /// <returns>The changed state.</returns>
    public UpdateState WithNotifiedAppRelease(AppVersion version)
    {
        ArgumentNullException.ThrowIfNull(version);
        return new UpdateState(SkippedVersions, Snoozes, NotifiedMinorReleases, PinnedProjects, SnoozesUntilOpened)
        {
            NotifiedAppRelease = version,
        };
    }

    /// <summary>
    /// Gets whether the user skipped a version.
    /// </summary>
    /// <param name="version">The version.</param>
    /// <returns><see langword="true"/> when the version is skipped.</returns>
    public bool IsSkipped(EditorVersion version)
    {
        return SkippedVersions.Contains(version);
    }

    /// <summary>
    /// Gets whether a version is snoozed: beyond a point in time, or because its release line is snoozed until a
    /// project is opened.
    /// </summary>
    /// <param name="version">The version.</param>
    /// <param name="now">The current time.</param>
    /// <returns><see langword="true"/> when the version's snooze ends after <paramref name="now"/>, or its line is
    /// snoozed until a project is opened.</returns>
    public bool IsSnoozed(EditorVersion version, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(version);
        return (Snoozes.TryGetValue(version, out DateTimeOffset until) && until > now)
            || SnoozesUntilOpened.Keys.Any(snoozed => snoozed.ReleaseLine == version.ReleaseLine);
    }

    /// <summary>
    /// Gets whether the user has been told about a minor release line.
    /// </summary>
    /// <param name="line">The release line.</param>
    /// <returns><see langword="true"/> when the line was already announced.</returns>
    public bool WasNotified(ReleaseLine line)
    {
        return NotifiedMinorReleases.Contains(line);
    }

    /// <summary>
    /// Returns a copy with a version skipped. Any snooze of that version is dropped.
    /// </summary>
    /// <param name="version">The version to skip.</param>
    /// <returns>The changed state.</returns>
    public UpdateState WithSkipped(EditorVersion version)
    {
        ArgumentNullException.ThrowIfNull(version);
        return new UpdateState(
            SkippedVersions.Append(version),
            Snoozes.Where(snooze => snooze.Key != version),
            NotifiedMinorReleases,
            PinnedProjects,
            SnoozesUntilOpened.Where(snooze => snooze.Key != version))
        {
            NotifiedAppRelease = NotifiedAppRelease,
        };
    }

    /// <summary>
    /// Returns a copy with a version snoozed, replacing any earlier snooze of it. Snoozes that ended at or before
    /// <paramref name="now"/> are dropped.
    /// </summary>
    /// <param name="version">The version to snooze.</param>
    /// <param name="until">When the snooze ends.</param>
    /// <param name="now">The current time.</param>
    /// <returns>The changed state.</returns>
    public UpdateState WithSnooze(EditorVersion version, DateTimeOffset until, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(version);
        return new UpdateState(
            SkippedVersions,
            Snoozes
                .Where(snooze => snooze.Key != version && snooze.Value > now)
                .Append(new KeyValuePair<EditorVersion, DateTimeOffset>(version, until)),
            NotifiedMinorReleases,
            PinnedProjects,
            SnoozesUntilOpened.Where(snooze => snooze.Key != version))
        {
            NotifiedAppRelease = NotifiedAppRelease,
        };
    }

    /// <summary>
    /// Returns a copy with a version snoozed until a project on its release line is opened, replacing any earlier
    /// snooze of it. Timed snoozes that ended at or before <paramref name="now"/> are dropped.
    /// </summary>
    /// <param name="version">The version to snooze.</param>
    /// <param name="now">The current time; only a project opened after it ends the snooze.</param>
    /// <returns>The changed state.</returns>
    public UpdateState WithSnoozeUntilOpened(EditorVersion version, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(version);
        return new UpdateState(
            SkippedVersions,
            Snoozes.Where(snooze => snooze.Key != version && snooze.Value > now),
            NotifiedMinorReleases,
            PinnedProjects,
            SnoozesUntilOpened
                .Where(snooze => snooze.Key != version)
                .Append(new KeyValuePair<EditorVersion, DateTimeOffset>(version, now)))
        {
            NotifiedAppRelease = NotifiedAppRelease,
        };
    }

    /// <summary>
    /// Returns a copy without the given snoozes until opened. A version snoozed again since, at another time, keeps
    /// its newer snooze.
    /// </summary>
    /// <param name="ended">The snoozes that have ended.</param>
    /// <returns>The changed state.</returns>
    public UpdateState WithoutSnoozesUntilOpened(IEnumerable<KeyValuePair<EditorVersion, DateTimeOffset>> ended)
    {
        ArgumentNullException.ThrowIfNull(ended);
        HashSet<KeyValuePair<EditorVersion, DateTimeOffset>> removed = [.. ended];
        return new UpdateState(
            SkippedVersions,
            Snoozes,
            NotifiedMinorReleases,
            PinnedProjects,
            SnoozesUntilOpened.Where(snooze => !removed.Contains(snooze)))
        {
            NotifiedAppRelease = NotifiedAppRelease,
        };
    }

    /// <summary>
    /// Returns a copy with a version no longer skipped.
    /// </summary>
    /// <param name="version">The version to offer again.</param>
    /// <returns>The changed state.</returns>
    public UpdateState WithoutSkipped(EditorVersion version)
    {
        ArgumentNullException.ThrowIfNull(version);
        return new UpdateState(
            SkippedVersions.Where(skipped => skipped != version),
            Snoozes,
            NotifiedMinorReleases,
            PinnedProjects,
            SnoozesUntilOpened)
        {
            NotifiedAppRelease = NotifiedAppRelease,
        };
    }

    /// <summary>
    /// Returns a copy with a version's snooze ended, whichever kind it is.
    /// </summary>
    /// <param name="version">The version to offer again.</param>
    /// <returns>The changed state.</returns>
    public UpdateState WithoutSnooze(EditorVersion version)
    {
        ArgumentNullException.ThrowIfNull(version);
        return new UpdateState(
            SkippedVersions,
            Snoozes.Where(snooze => snooze.Key != version),
            NotifiedMinorReleases,
            PinnedProjects,
            SnoozesUntilOpened.Where(snooze => snooze.Key != version))
        {
            NotifiedAppRelease = NotifiedAppRelease,
        };
    }

    /// <summary>
    /// Returns a copy with a minor release line recorded as announced.
    /// </summary>
    /// <param name="line">The release line.</param>
    /// <returns>The changed state.</returns>
    public UpdateState WithNotifiedMinorRelease(ReleaseLine line)
    {
        return new UpdateState(SkippedVersions, Snoozes, NotifiedMinorReleases.Append(line), PinnedProjects, SnoozesUntilOpened)
        {
            NotifiedAppRelease = NotifiedAppRelease,
        };
    }

    /// <summary>
    /// Gets whether a project is pinned to its editor.
    /// </summary>
    /// <param name="projectPath">The project's folder.</param>
    /// <returns><see langword="true"/> when the project is pinned.</returns>
    public bool IsPinned(string projectPath)
    {
        return PinnedProjects.Contains(projectPath);
    }

    /// <summary>
    /// Returns a copy with a project pinned to its editor, or unpinned.
    /// </summary>
    /// <param name="projectPath">The project's folder.</param>
    /// <param name="isPinned">Whether the project is pinned.</param>
    /// <returns>The changed copy.</returns>
    public UpdateState WithPinned(string projectPath, bool isPinned)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(projectPath);
        IEnumerable<string> others = PinnedProjects.Where(path => !string.Equals(path, projectPath, StringComparison.Ordinal));
        return new UpdateState(
            SkippedVersions,
            Snoozes,
            NotifiedMinorReleases,
            isPinned ? others.Append(projectPath) : others,
            SnoozesUntilOpened)
        {
            NotifiedAppRelease = NotifiedAppRelease,
        };
    }
}
