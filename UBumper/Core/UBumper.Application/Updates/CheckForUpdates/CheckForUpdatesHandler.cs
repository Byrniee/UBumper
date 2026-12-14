using FluentValidation;
using FluentValidation.Results;
using UBumper.Abstractions.Handlers;
using UBumper.Abstractions.Updates.CheckForUpdates;
using UBumper.Application.Mapping;
using UBumper.Application.Releases;
using UBumper.Domain.Editors;
using UBumper.Domain.Preferences;
using UBumper.Domain.Projects;
using UBumper.Domain.Releases;
using UBumper.Domain.Results;
using UBumper.Domain.Updates;
using UBumper.Domain.Versions;

namespace UBumper.Application.Updates.CheckForUpdates;

/// <summary>
/// Works out, for each release line the registered projects use, the newest final patch and which projects are
/// behind it, and which new minor releases to announce.
/// </summary>
/// <remarks>
/// <para>Rules:</para>
/// <list type="bullet">
/// <item>Only final (<c>f</c>) releases are ever offered. Projects on an alpha, beta or experimental editor are
/// not tracked at all: they are returned in <see cref="CheckForUpdatesResponse.PreReleaseProjects"/>, get no patch
/// offer and do not count as using their line for minor notices. Projects on a legacy <c>p</c> release count as
/// released.</item>
/// <item>A line with an installed final editor takes its target from the dry-run upgrade list (the newest final
/// among the installed versions and their targets). Any other line takes it from Unity's release list, read at
/// most once per check and only when needed. If the list cannot be read, or has no final release of the line, the
/// line is reported in <see cref="CheckForUpdatesResponse.Problems"/>.</item>
/// <item>Targets the user skipped, or snoozed until after now, are left out. An expired snooze no longer hides
/// the target.</item>
/// <item>A snooze until a project is opened hides its whole release line. It ends, and is removed from the state,
/// once any registered project on the line was modified after the snooze was made: Unity changes the project
/// folder's time when it opens and closes a project.</item>
/// <item>Failing to read the settings, the state, the projects or the dry-run upgrade list fails the whole check;
/// failing to read the release list or one target's release details only affects what needed it.</item>
/// <item>Minor notices (when turned on): for each major in use, the newest final release whose minor is above
/// every minor in use, unless that line was already announced. The check does not record notices; the caller records a
/// notice once it has shown it, with <c>MarkMinorReleaseNotified</c>.</item>
/// </list>
/// </remarks>
internal sealed class CheckForUpdatesHandler : IRequestHandler<CheckForUpdatesRequest, CheckForUpdatesResponse>
{
    private readonly IValidator<CheckForUpdatesRequest> _validator;
    private readonly IProjectRegistry _projectRegistry;
    private readonly IEditorCatalog _editorCatalog;
    private readonly IReleaseListReader _releaseListReader;
    private readonly IPreferencesStore _preferencesStore;
    private readonly IUpdateStateStore _updateStateStore;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="CheckForUpdatesHandler"/> class.
    /// </summary>
    /// <param name="validator">Validates the request.</param>
    /// <param name="projectRegistry">Lists the registered projects.</param>
    /// <param name="editorCatalog">Lists installed editors' upgrades and release details.</param>
    /// <param name="releaseListReader">Reads Unity's release list.</param>
    /// <param name="preferencesStore">Loads the user's settings.</param>
    /// <param name="updateStateStore">Loads the skipped, snoozed and announced versions.</param>
    /// <param name="timeProvider">Gives the current time.</param>
    public CheckForUpdatesHandler(
        IValidator<CheckForUpdatesRequest> validator,
        IProjectRegistry projectRegistry,
        IEditorCatalog editorCatalog,
        IReleaseListReader releaseListReader,
        IPreferencesStore preferencesStore,
        IUpdateStateStore updateStateStore,
        TimeProvider timeProvider)
    {
        _validator = validator;
        _projectRegistry = projectRegistry;
        _editorCatalog = editorCatalog;
        _releaseListReader = releaseListReader;
        _preferencesStore = preferencesStore;
        _updateStateStore = updateStateStore;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public async Task<OperationResult<CheckForUpdatesResponse>> HandleAsync(CheckForUpdatesRequest request, CancellationToken cancellationToken)
    {
        ValidationResult validation = await _validator.ValidateAsync(request, cancellationToken).ConfigureAwait(false);
        if (!validation.IsValid)
        {
            return OperationResult<CheckForUpdatesResponse>.Failure(validation.MapToOperationError());
        }

        OperationResult<UserPreferences> preferences = await _preferencesStore.LoadAsync(cancellationToken).ConfigureAwait(false);
        if (!preferences.IsSuccess)
        {
            return OperationResult<CheckForUpdatesResponse>.Failure(preferences.Error);
        }

        OperationResult<UpdateState> state = await _updateStateStore.LoadAsync(cancellationToken).ConfigureAwait(false);
        if (!state.IsSuccess)
        {
            return OperationResult<CheckForUpdatesResponse>.Failure(state.Error);
        }

        OperationResult<IReadOnlyList<UnityProject>> projects = await _projectRegistry.GetProjectsAsync(cancellationToken).ConfigureAwait(false);
        if (!projects.IsSuccess)
        {
            return OperationResult<CheckForUpdatesResponse>.Failure(projects.Error);
        }

        OperationResult<UpdateState> current = await EndOpenedSnoozesAsync(state.Value, projects.Value, cancellationToken).ConfigureAwait(false);
        if (!current.IsSuccess)
        {
            return OperationResult<CheckForUpdatesResponse>.Failure(current.Error);
        }

        List<UnityProject> tracked = projects.Value.Where(project => IsReleased(project.Version)).ToList();
        List<UnityProject> preRelease = projects.Value.Where(project => !IsReleased(project.Version)).ToList();
        if (tracked.Count == 0)
        {
            return OperationResult<CheckForUpdatesResponse>.Success(new CheckForUpdatesResponse([], [], [], preRelease));
        }

        OperationResult<IReadOnlyList<PatchUpgrade>> upgrades = await _editorCatalog.GetAvailableUpgradesAsync(cancellationToken).ConfigureAwait(false);
        if (!upgrades.IsSuccess)
        {
            return OperationResult<CheckForUpdatesResponse>.Failure(upgrades.Error);
        }

        DateTimeOffset now = _timeProvider.GetUtcNow();
        HashSet<EditorVersion> installed = upgrades.Value.Select(upgrade => upgrade.Current).ToHashSet();
        OperationResult<IReadOnlyList<ReleaseSummary>>? releases = null;
        List<PatchUpdate> updates = [];
        List<UpdateCheckProblem> problems = [];

        foreach (IGrouping<ReleaseLine, UnityProject> group in tracked.GroupBy(project => project.Version.ReleaseLine).OrderBy(group => group.Key))
        {
            ReleaseLine line = group.Key;
            List<UnityProject> lineProjects = group.OrderBy(project => project.Title, StringComparer.CurrentCultureIgnoreCase).ToList();

            EditorVersion? target = NewestFinalFromUpgrades(upgrades.Value, line);
            if (target is null)
            {
                releases ??= await _releaseListReader.GetAllReleasesAsync(cancellationToken).ConfigureAwait(false);
                if (!releases.IsSuccess)
                {
                    problems.Add(new UpdateCheckProblem(
                        line,
                        lineProjects,
                        releases.Error with
                        {
                            Message = $"No editor of {line} is installed, and Unity's release list could not be read to find its newest patch: {releases.Error.Message}",
                        }));
                    continue;
                }

                target = NewestFinal(releases.Value.Select(release => release.Version).Where(version => version.ReleaseLine == line));
                if (target is null)
                {
                    problems.Add(new UpdateCheckProblem(
                        line,
                        lineProjects,
                        new OperationError(ErrorKind.NotFound, $"No editor of {line} is installed, and Unity's release list has no final release of {line}.")));
                    continue;
                }
            }

            List<UnityProject> behind = lineProjects.Where(project => project.Version < target && !current.Value.IsPinned(project.Path)).ToList();
            List<UnityProject> pinned = lineProjects.Where(project => project.Version < target && current.Value.IsPinned(project.Path)).ToList();
            if (behind.Count == 0 || current.Value.IsSkipped(target) || current.Value.IsSnoozed(target, now))
            {
                continue;
            }

            OperationResult<ReleaseInfo> release = await _editorCatalog.GetReleaseInfoAsync(target, cancellationToken).ConfigureAwait(false);
            if (!release.IsSuccess)
            {
                problems.Add(new UpdateCheckProblem(
                    line,
                    behind,
                    release.Error with { Message = $"The details of {target} could not be read: {release.Error.Message}" }));
                continue;
            }

            updates.Add(new PatchUpdate(line, target, release.Value, behind, installed.Contains(target)) { PinnedProjects = pinned });
        }

        List<MinorReleaseNotice> notices = [];
        if (preferences.Value.NotifyAboutMinorReleases)
        {
            releases ??= await _releaseListReader.GetAllReleasesAsync(cancellationToken).ConfigureAwait(false);
            if (releases.IsSuccess)
            {
                notices.AddRange(FindMinorReleases(tracked, releases.Value, current.Value));
            }
            else
            {
                problems.Add(new UpdateCheckProblem(
                    null,
                    [],
                    releases.Error with { Message = $"Unity's release list could not be read to look for new minor releases: {releases.Error.Message}" }));
            }
        }

        return OperationResult<CheckForUpdatesResponse>.Success(new CheckForUpdatesResponse(updates, notices, problems, preRelease));
    }

    private static bool IsReleased(EditorVersion version)
    {
        return version.Stream is ReleaseStream.Final or ReleaseStream.Patch;
    }

    private static EditorVersion? NewestFinal(IEnumerable<EditorVersion> versions)
    {
        return versions.Where(version => version.Stream == ReleaseStream.Final).Max();
    }

    private static EditorVersion? NewestFinalFromUpgrades(IEnumerable<PatchUpgrade> upgrades, ReleaseLine line)
    {
        List<EditorVersion> versions = [];
        foreach (PatchUpgrade upgrade in upgrades.Where(upgrade => upgrade.Current.ReleaseLine == line))
        {
            versions.Add(upgrade.Current);
            if (upgrade.Target is not null && upgrade.Target.ReleaseLine == line)
            {
                versions.Add(upgrade.Target);
            }
        }

        return NewestFinal(versions);
    }

    private static List<MinorReleaseNotice> FindMinorReleases(
        IEnumerable<UnityProject> tracked,
        IReadOnlyList<ReleaseSummary> releases,
        UpdateState state)
    {
        List<MinorReleaseNotice> notices = [];
        IEnumerable<IGrouping<int, ReleaseLine>> majors = tracked
            .Select(project => project.Version.ReleaseLine)
            .Distinct()
            .GroupBy(line => line.Major)
            .OrderBy(group => group.Key);
        foreach (IGrouping<int, ReleaseLine> major in majors)
        {
            ReleaseLine newestInUse = major.Max();
            EditorVersion? newest = NewestFinal(releases
                .Select(release => release.Version)
                .Where(version => version.Major == major.Key && version.Minor > newestInUse.Minor));
            if (newest is not null && !state.WasNotified(newest.ReleaseLine))
            {
                notices.Add(new MinorReleaseNotice(newest.ReleaseLine, newest, newestInUse));
            }
        }

        return notices;
    }

    /// <summary>
    /// Removes the snoozes until opened whose release line has had a project opened since. The state is loaded again
    /// before saving, so what the user changed while the projects were being listed is kept.
    /// </summary>
    private async Task<OperationResult<UpdateState>> EndOpenedSnoozesAsync(
        UpdateState state,
        IReadOnlyList<UnityProject> projects,
        CancellationToken cancellationToken)
    {
        List<KeyValuePair<EditorVersion, DateTimeOffset>> ended = state.SnoozesUntilOpened
            .Where(snooze => projects.Any(project =>
                project.Version.ReleaseLine == snooze.Key.ReleaseLine && project.LastModified > snooze.Value))
            .ToList();
        if (ended.Count == 0)
        {
            return OperationResult<UpdateState>.Success(state);
        }

        OperationResult<UpdateState> latest = await _updateStateStore.LoadAsync(cancellationToken).ConfigureAwait(false);
        if (!latest.IsSuccess)
        {
            return latest;
        }

        UpdateState changed = latest.Value.WithoutSnoozesUntilOpened(ended);
        OperationResult saved = await _updateStateStore.SaveAsync(changed, cancellationToken).ConfigureAwait(false);
        return saved.IsSuccess
            ? OperationResult<UpdateState>.Success(changed)
            : OperationResult<UpdateState>.Failure(saved.Error);
    }
}
