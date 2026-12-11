using UBumper.Domain.Versions;

namespace UBumper.Domain.Updates;

/// <summary>
/// What the user has done with past update notifications: versions skipped, versions snoozed, minor releases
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
    public UpdateState(
        IEnumerable<EditorVersion> skippedVersions,
        IEnumerable<KeyValuePair<EditorVersion, DateTimeOffset>> snoozes,
        IEnumerable<ReleaseLine> notifiedMinorReleases,
        IEnumerable<string>? pinnedProjects = null)
    {
        ArgumentNullException.ThrowIfNull(skippedVersions);
        ArgumentNullException.ThrowIfNull(snoozes);
        ArgumentNullException.ThrowIfNull(notifiedMinorReleases);

        SkippedVersions = new HashSet<EditorVersion>(skippedVersions);
        Snoozes = new Dictionary<EditorVersion, DateTimeOffset>(snoozes);
        NotifiedMinorReleases = new HashSet<ReleaseLine>(notifiedMinorReleases);
        PinnedProjects = new HashSet<string>(pinnedProjects ?? [], StringComparer.Ordinal);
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
    /// Gets the minor release lines the user has already been told about.
    /// </summary>
    public IReadOnlySet<ReleaseLine> NotifiedMinorReleases { get; }

    /// <summary>
    /// Gets the folders of the projects pinned to their editor. A pinned project is never offered a patch.
    /// </summary>
    public IReadOnlySet<string> PinnedProjects { get; }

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
    /// Gets whether a version is snoozed beyond a point in time.
    /// </summary>
    /// <param name="version">The version.</param>
    /// <param name="now">The current time.</param>
    /// <returns><see langword="true"/> when the version's snooze ends after <paramref name="now"/>.</returns>
    public bool IsSnoozed(EditorVersion version, DateTimeOffset now)
    {
        return Snoozes.TryGetValue(version, out DateTimeOffset until) && until > now;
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
            PinnedProjects);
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
            PinnedProjects);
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
            PinnedProjects);
    }

    /// <summary>
    /// Returns a copy with a version's snooze ended.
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
            PinnedProjects);
    }

    /// <summary>
    /// Returns a copy with a minor release line recorded as announced.
    /// </summary>
    /// <param name="line">The release line.</param>
    /// <returns>The changed state.</returns>
    public UpdateState WithNotifiedMinorRelease(ReleaseLine line)
    {
        return new UpdateState(SkippedVersions, Snoozes, NotifiedMinorReleases.Append(line), PinnedProjects);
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
        return new UpdateState(SkippedVersions, Snoozes, NotifiedMinorReleases, isPinned ? others.Append(projectPath) : others);
    }
}
