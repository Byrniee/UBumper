using FluentValidation;
using FluentValidation.Results;
using UBumper.Abstractions.Handlers;
using UBumper.Abstractions.Projects.UpgradeProjects;
using UBumper.Application.Mapping;
using UBumper.Domain.Editors;
using UBumper.Domain.Preferences;
using UBumper.Domain.Projects;
using UBumper.Domain.Releases;
using UBumper.Domain.Results;
using UBumper.Domain.Versions;

namespace UBumper.Application.Projects.UpgradeProjects;

/// <summary>
/// Moves projects to a patch release one at a time. Projects open in an editor are skipped; a failure does not stop
/// the rest; cancelling stops between projects, never in the middle of one.
/// </summary>
internal sealed class UpgradeProjectsHandler : IRequestHandler<UpgradeProjectsRequest, UpgradeProjectsResponse>
{
    private readonly IValidator<UpgradeProjectsRequest> _validator;
    private readonly IProjectRegistry _projectRegistry;
    private readonly IProjectVersionFile _projectVersionFile;
    private readonly IProjectUpgrader _projectUpgrader;
    private readonly IEditorCatalog _editorCatalog;

    /// <summary>
    /// Initializes a new instance of the <see cref="UpgradeProjectsHandler"/> class.
    /// </summary>
    /// <param name="validator">Validates the request.</param>
    /// <param name="projectRegistry">Lists the running editors.</param>
    /// <param name="projectVersionFile">Reads and writes <c>ProjectVersion.txt</c> (Quick moves).</param>
    /// <param name="projectUpgrader">Runs the editor headless (Full moves).</param>
    /// <param name="editorCatalog">Reads the target's changeset (Quick moves).</param>
    public UpgradeProjectsHandler(
        IValidator<UpgradeProjectsRequest> validator,
        IProjectRegistry projectRegistry,
        IProjectVersionFile projectVersionFile,
        IProjectUpgrader projectUpgrader,
        IEditorCatalog editorCatalog)
    {
        _validator = validator;
        _projectRegistry = projectRegistry;
        _projectVersionFile = projectVersionFile;
        _projectUpgrader = projectUpgrader;
        _editorCatalog = editorCatalog;
    }

    /// <inheritdoc />
    public async Task<OperationResult<UpgradeProjectsResponse>> HandleAsync(UpgradeProjectsRequest request, CancellationToken cancellationToken)
    {
        ValidationResult validation = await _validator.ValidateAsync(request, cancellationToken).ConfigureAwait(false);
        if (!validation.IsValid)
        {
            return OperationResult<UpgradeProjectsResponse>.Failure(validation.MapToOperationError());
        }

        // Without the running editors there is no telling which projects are open, and moving an open project
        // under its editor's feet is not safe.
        OperationResult<IReadOnlyList<RunningEditor>> running = await _projectRegistry.GetRunningEditorsAsync(cancellationToken).ConfigureAwait(false);
        if (!running.IsSuccess)
        {
            return OperationResult<UpgradeProjectsResponse>.Failure(running.Error);
        }

        HashSet<string> openPaths = ProjectPaths.ToSet(running.Value.Select(editor => editor.ProjectPath));
        ProjectUpgradeOutcome[] outcomes = request.Projects.Select((item, index) => item.MapToProjectUpgradeOutcome(index)).ToArray();
        ChangesetLookup changeset = new(_editorCatalog, request.Target);
        bool cancelled = false;

        for (int index = 0; index < outcomes.Length; index++)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                cancelled = true;
                for (int rest = index; rest < outcomes.Length; rest++)
                {
                    Report(request, outcomes, outcomes[rest] with { Status = ProjectUpgradeStatus.NotStarted, Reason = "Cancelled before it started." });
                }

                break;
            }

            ProjectUpgradeOutcome outcome = outcomes[index];
            if (openPaths.Contains(ProjectPaths.Normalize(outcome.Path)))
            {
                Report(request, outcomes, outcome with { Status = ProjectUpgradeStatus.Skipped, Reason = "It is open in Unity. Close it and update it later." });
                continue;
            }

            Report(request, outcomes, outcome with { Status = ProjectUpgradeStatus.Upgrading });

            // A started move always finishes: stopping the editor or a write half-way could leave the project broken.
            ProjectUpgradeOutcome finished = await UpgradeOneAsync(outcomes[index], request.Target, changeset).ConfigureAwait(false);
            Report(request, outcomes, finished);
        }

        return OperationResult<UpgradeProjectsResponse>.Success(new UpgradeProjectsResponse(request.Target, outcomes, cancelled));
    }

    private static void Report(UpgradeProjectsRequest request, ProjectUpgradeOutcome[] outcomes, ProjectUpgradeOutcome outcome)
    {
        outcomes[outcome.Index] = outcome;
        request.Progress?.Report(outcome);
    }

    private async Task<ProjectUpgradeOutcome> UpgradeOneAsync(ProjectUpgradeOutcome outcome, EditorVersion target, ChangesetLookup changeset)
    {
        OperationResult<ProjectVersion> current = await _projectVersionFile.ReadAsync(outcome.Path, CancellationToken.None).ConfigureAwait(false);
        if (!current.IsSuccess)
        {
            return outcome with { Status = ProjectUpgradeStatus.Failed, Reason = $"Could not read its ProjectVersion.txt: {current.Error.Message}" };
        }

        EditorVersion previous = current.Value.Version;
        outcome = outcome with { PreviousVersion = previous };
        if (previous.ReleaseLine != target.ReleaseLine)
        {
            return outcome with { Status = ProjectUpgradeStatus.Skipped, Reason = $"It uses Unity {previous}, which is not in the {target.ReleaseLine} line." };
        }

        if (previous == target)
        {
            return outcome with { Status = ProjectUpgradeStatus.Skipped, Reason = $"It is already on Unity {target}." };
        }

        if (previous > target)
        {
            return outcome with { Status = ProjectUpgradeStatus.Skipped, Reason = $"It is on Unity {previous}, which is newer than {target}." };
        }

        OperationResult moved;
        if (outcome.Mode == UpgradeMode.Quick)
        {
            OperationResult<ReleaseInfo> release = await changeset.GetAsync().ConfigureAwait(false);
            if (!release.IsSuccess)
            {
                return outcome with { Status = ProjectUpgradeStatus.Failed, Reason = $"Could not look up the changeset of Unity {target}: {release.Error.Message}" };
            }

            moved = await _projectVersionFile.WriteAsync(outcome.Path, target, release.Value.Changeset, CancellationToken.None).ConfigureAwait(false);
        }
        else
        {
            moved = await _projectUpgrader.UpgradeAsync(outcome.Path, target, CancellationToken.None).ConfigureAwait(false);
        }

        return moved.IsSuccess
            ? outcome with { Status = ProjectUpgradeStatus.Upgraded, Reason = null }
            : outcome with { Status = ProjectUpgradeStatus.Failed, Reason = moved.Error.Message };
    }

    /// <summary>
    /// Looks the target's release details up once, the first time a Quick move needs them.
    /// </summary>
    private sealed class ChangesetLookup
    {
        private readonly IEditorCatalog _editorCatalog;
        private readonly EditorVersion _target;
        private OperationResult<ReleaseInfo>? _release;

        /// <summary>
        /// Initializes a new instance of the <see cref="ChangesetLookup"/> class.
        /// </summary>
        /// <param name="editorCatalog">Reads release details.</param>
        /// <param name="target">The release to look up.</param>
        public ChangesetLookup(IEditorCatalog editorCatalog, EditorVersion target)
        {
            _editorCatalog = editorCatalog;
            _target = target;
        }

        /// <summary>
        /// Gets the release details, looking them up the first time.
        /// </summary>
        /// <returns>The release details, or the failure.</returns>
        public async Task<OperationResult<ReleaseInfo>> GetAsync()
        {
            _release ??= await _editorCatalog.GetReleaseInfoAsync(_target, CancellationToken.None).ConfigureAwait(false);
            return _release;
        }
    }
}
