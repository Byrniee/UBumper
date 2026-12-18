using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UBumper.Abstractions.Editors.InstallPatch;
using UBumper.Abstractions.Editors.RemoveUnusedEditor;
using UBumper.Abstractions.Platform;
using UBumper.Abstractions.Preferences.GetPreferences;
using UBumper.Abstractions.Projects.FindOpenProjects;
using UBumper.Abstractions.Projects.SetProjectPinned;
using UBumper.Abstractions.Projects.UpgradeProjects;
using UBumper.Abstractions.Updates.CheckForUpdates;
using UBumper.Abstractions.Updates.Monitoring;
using UBumper.Abstractions.Updates.SkipVersion;
using UBumper.Abstractions.Updates.SnoozeUpdate;
using UBumper.Desktop.Mapping;
using UBumper.Desktop.Services;
using UBumper.Domain.Editors;
using UBumper.Domain.Preferences;
using UBumper.Domain.Projects;
using UBumper.Domain.Releases;
using UBumper.Domain.Results;
using UBumper.Domain.Versions;

namespace UBumper.Desktop.ViewModels.UpdateFlow;

/// <summary>
/// One release line's page in the main window: choose the projects, Quick or Full, and pins; then install the editor
/// if needed, move the projects, remove the old editors if allowed, and show a summary.
/// </summary>
internal sealed partial class UpdateViewModel : ObservableObject
{
    private readonly UpdateFlowHandlers _handlers;
    private readonly IUpdateCheckTrigger _checkTrigger;
    private readonly IUrlLauncher _urlLauncher;
    private readonly IUiDispatcher _dispatcher;
    private CancellationTokenSource? _operation;
    private EditorVersion? _upgradedFrom;
    private bool _removeOldSetting = true;
    private bool _checkRequested;
    private bool _isLoaded;

    /// <summary>
    /// Initializes a new instance of the <see cref="UpdateViewModel"/> class.
    /// </summary>
    /// <param name="update">The update to install.</param>
    /// <param name="handlers">The use cases the page calls.</param>
    /// <param name="checkTrigger">Starts a new update check when the page is done.</param>
    /// <param name="urlLauncher">Opens the release notes.</param>
    /// <param name="dispatcher">Runs progress reports on the UI thread.</param>
    public UpdateViewModel(
        PatchUpdate update,
        UpdateFlowHandlers handlers,
        IUpdateCheckTrigger checkTrigger,
        IUrlLauncher urlLauncher,
        IUiDispatcher dispatcher)
    {
        ArgumentNullException.ThrowIfNull(update);

        Update = update;
        _handlers = handlers;
        _checkTrigger = checkTrigger;
        _urlLauncher = urlLauncher;
        _dispatcher = dispatcher;
        IsEditorInstalled = update.IsTargetInstalled;
        Step = UpdateStep.Projects;
        InstallStatusText = "Starting the install…";
        IsInstallIndeterminate = true;
        ProjectCount = update.Projects.Count;
        Projects.CollectionChanged += OnProjectListChanged;
        PinnedProjects.CollectionChanged += OnProjectListChanged;
    }

    /// <summary>
    /// Raised when the update is dealt with (moved, snoozed or skipped), so the page can leave the window.
    /// </summary>
    public event EventHandler? Resolved;

    /// <summary>
    /// Gets the update.
    /// </summary>
    public PatchUpdate Update { get; }

    /// <summary>
    /// Gets the page heading, such as <c>Unity 6000.3.30f1</c>.
    /// </summary>
    public string Title => $"Unity {Update.Target}";

    /// <summary>
    /// Gets the line under the heading, such as <c>Patch for 6000.3 · Released 3 Dec 2026</c>.
    /// </summary>
    public string DetailText => Update.Release.ReleaseDate is DateTimeOffset date
        ? $"Patch for {Update.Line} · Released {date.ToString("d MMM yyyy", CultureInfo.InvariantCulture)}"
        : $"Patch for {Update.Line}";

    /// <summary>
    /// Gets the sidebar text, such as <c>6000.3 → 30f1</c>.
    /// </summary>
    public string SidebarText => $"{Update.Line} → {ShortTarget}";

    /// <summary>
    /// Gets the target without its release line, such as <c>30f1</c>.
    /// </summary>
    public string ShortTarget
    {
        get
        {
            string target = Update.Target.ToString();
            string prefix = Update.Line + ".";
            return target.StartsWith(prefix, StringComparison.Ordinal) ? target[prefix.Length..] : target;
        }
    }

    /// <summary>
    /// Gets the projects that can be offered the update.
    /// </summary>
    public ObservableCollection<ProjectChoiceViewModel> Projects { get; } = [];

    /// <summary>
    /// Gets the projects on this line that are pinned to their editor.
    /// </summary>
    public ObservableCollection<ProjectChoiceViewModel> PinnedProjects { get; } = [];

    /// <summary>
    /// Gets the chosen projects' progress.
    /// </summary>
    public ObservableCollection<ProjectProgressViewModel> Progress { get; } = [];

    /// <summary>
    /// Gets the summary lines for the projects that were moved.
    /// </summary>
    public ObservableCollection<string> UpgradedLines { get; } = [];

    /// <summary>
    /// Gets the summary lines for the projects that were skipped or not started, with the reasons.
    /// </summary>
    public ObservableCollection<string> SkippedLines { get; } = [];

    /// <summary>
    /// Gets the summary lines for the projects that failed, with the reasons.
    /// </summary>
    public ObservableCollection<string> FailedLines { get; } = [];

    /// <summary>
    /// Gets the summary lines about old editors: removed, or kept and why.
    /// </summary>
    public ObservableCollection<string> EditorLines { get; } = [];

    /// <summary>
    /// Gets or sets the stage shown.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsInstallStep), nameof(IsLicenceStep), nameof(IsProjectsStep), nameof(IsUpgradingStep), nameof(IsSummaryStep))]
    public partial UpdateStep Step { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether work is running.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(
        nameof(UpgradeCommand),
        nameof(RetryInstallCommand),
        nameof(AcceptLicencesCommand),
        nameof(BackToProjectsCommand),
        nameof(PinCommand),
        nameof(UnpinCommand),
        nameof(SnoozeCommand),
        nameof(SkipCommand))]
    public partial bool IsBusy { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the new editor is installed.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EditorStatusText), nameof(PrimaryText))]
    public partial bool IsEditorInstalled { get; set; }

    /// <summary>
    /// Gets or sets the number of projects that can be offered the update, for the sidebar.
    /// </summary>
    [ObservableProperty]
    public partial int ProjectCount { get; set; }

    /// <summary>
    /// Gets or sets the number of projects ticked to move.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PrimaryText))]
    [NotifyCanExecuteChangedFor(nameof(UpgradeCommand))]
    public partial int ChosenCount { get; set; }

    /// <summary>
    /// Gets or sets the "remove the old editors" text, naming the versions the chosen projects move off.
    /// </summary>
    [ObservableProperty]
    public partial string? RemoveOldText { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the "remove the old editors" box shows: the setting is on, and a
    /// chosen project moves off an older editor.
    /// </summary>
    [ObservableProperty]
    public partial bool ShowRemoveOld { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether to remove the old editors after this run, once no project uses them.
    /// </summary>
    [ObservableProperty]
    public partial bool RemoveOldEditors { get; set; } = true;

    /// <summary>
    /// Gets or sets the message shown when something failed.
    /// </summary>
    [ObservableProperty]
    public partial string? ErrorMessage { get; set; }

    /// <summary>
    /// Gets or sets the install's status line.
    /// </summary>
    [ObservableProperty]
    public partial string InstallStatusText { get; set; }

    /// <summary>
    /// Gets or sets the download percentage.
    /// </summary>
    [ObservableProperty]
    public partial double InstallPercent { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the progress bar has no percentage to show.
    /// </summary>
    [ObservableProperty]
    public partial bool IsInstallIndeterminate { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the install can be tried again.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RetryInstallCommand))]
    public partial bool CanRetryInstall { get; set; }

    /// <summary>
    /// Gets or sets what the CLI said about the licence terms to accept.
    /// </summary>
    [ObservableProperty]
    public partial string? LicenceMessage { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether a cancel is waiting for the current project to finish.
    /// </summary>
    [ObservableProperty]
    public partial bool IsCancelling { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether a ticked project is set to Full, so the script-updater note shows.
    /// </summary>
    [ObservableProperty]
    public partial bool ShowFullNote { get; set; }

    /// <summary>
    /// Gets or sets the status line under the progress list.
    /// </summary>
    [ObservableProperty]
    public partial string? UpgradeStatusText { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the summary lists moved projects.
    /// </summary>
    [ObservableProperty]
    public partial bool HasUpgraded { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the summary lists skipped projects.
    /// </summary>
    [ObservableProperty]
    public partial bool HasSkipped { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the summary lists failed projects.
    /// </summary>
    [ObservableProperty]
    public partial bool HasFailed { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the run was cancelled before every project was tried.
    /// </summary>
    [ObservableProperty]
    public partial bool WasCancelled { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether every project on the line is pinned, so there is nothing to offer.
    /// </summary>
    [ObservableProperty]
    public partial bool AllPinned { get; set; }

    /// <summary>
    /// Gets or sets the heading of the pinned list, such as <c>2 pinned projects are not offered this update</c>.
    /// </summary>
    [ObservableProperty]
    public partial string? PinnedHeader { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether any project on the line is pinned.
    /// </summary>
    [ObservableProperty]
    public partial bool HasPinned { get; set; }

    /// <summary>
    /// Gets the editor's state, shown beside the heading.
    /// </summary>
    public string EditorStatusText => IsEditorInstalled ? "Installed" : "Not installed yet";

    /// <summary>
    /// Gets the main button's text, such as <c>Install and update 4 projects</c>.
    /// </summary>
    public string PrimaryText
    {
        get
        {
            if (ChosenCount == 0)
            {
                return "Choose a project to update";
            }

            string projects = ChosenCount == 1 ? "1 project" : $"{ChosenCount} projects";
            return IsEditorInstalled ? $"Update {projects}" : $"Install and update {projects}";
        }
    }

    /// <summary>
    /// Gets or sets whether every project that can be chosen is ticked: <see langword="null"/> when only some are.
    /// Setting it ticks or unticks them all.
    /// </summary>
    public bool? AreAllSelected
    {
        get
        {
            List<ProjectChoiceViewModel> selectable = Projects.Where(project => project.CanSelect).ToList();
            if (selectable.Count == 0 || selectable.All(project => !project.IsSelected))
            {
                return false;
            }

            return selectable.All(project => project.IsSelected) ? true : null;
        }

        set
        {
            bool select = value != false;
            foreach (ProjectChoiceViewModel project in Projects.Where(project => project.CanSelect))
            {
                project.IsSelected = select;
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether the install progress shows.
    /// </summary>
    public bool IsInstallStep => Step == UpdateStep.Install;

    /// <summary>
    /// Gets a value indicating whether the licence question shows.
    /// </summary>
    public bool IsLicenceStep => Step == UpdateStep.Licence;

    /// <summary>
    /// Gets a value indicating whether the project list shows.
    /// </summary>
    public bool IsProjectsStep => Step == UpdateStep.Projects;

    /// <summary>
    /// Gets a value indicating whether the progress list shows.
    /// </summary>
    public bool IsUpgradingStep => Step == UpdateStep.Upgrading;

    /// <summary>
    /// Gets a value indicating whether the summary shows.
    /// </summary>
    public bool IsSummaryStep => Step == UpdateStep.Summary;

    /// <summary>
    /// Called when the window has closed: stops an install, stops an upgrade run after the current project, and
    /// asks for a fresh update check so the tray reflects what changed.
    /// </summary>
    public void OnClosed()
    {
        _operation?.Cancel();
        RequestCheckOnce();
    }

    /// <summary>
    /// Loads the page: the default upgrade mode, the old-editor setting, and which projects are open in Unity.
    /// Runs once; later calls do nothing.
    /// </summary>
    /// <returns>A task that completes when the projects are listed.</returns>
    [RelayCommand]
    private async Task LoadAsync()
    {
        if (_isLoaded)
        {
            return;
        }

        _isLoaded = true;
        ErrorMessage = null;
        IsBusy = true;

        OperationResult<GetPreferencesResponse> preferences = await _handlers.Preferences.HandleAsync(new GetPreferencesRequest(), CancellationToken.None);
        UpgradeMode mode = preferences.IsSuccess ? preferences.Value.Preferences.DefaultUpgradeMode : UpgradeMode.Quick;
        _removeOldSetting = !preferences.IsSuccess || preferences.Value.Preferences.RemoveOldEditors;

        List<string> paths = Update.Projects.Select(project => project.Path).ToList();
        OperationResult<FindOpenProjectsResponse> open = await _handlers.FindOpenProjects.HandleAsync(new FindOpenProjectsRequest(paths), CancellationToken.None);
        HashSet<string> openPaths = open.IsSuccess ? [.. open.Value.OpenProjectPaths] : [];
        if (!open.IsSuccess)
        {
            ErrorMessage = $"Could not check which projects are open in Unity ({open.Error.Message}). A project that is open is still skipped when the update runs.";
        }

        foreach (UnityProject project in Update.Projects)
        {
            Projects.Add(new ProjectChoiceViewModel(project, mode, openPaths.Contains(project.Path)));
        }

        foreach (UnityProject project in Update.PinnedProjects)
        {
            PinnedProjects.Add(new ProjectChoiceViewModel(project, mode, isOpen: false) { IsSelected = false });
        }

        IsBusy = false;
        RefreshChoices();
    }

    /// <summary>
    /// Installs the editor if needed, then moves the ticked projects, removes the old editors if allowed, and shows
    /// the summary.
    /// </summary>
    /// <returns>A task that completes when the summary shows, or the install stopped.</returns>
    [RelayCommand(CanExecute = nameof(CanUpgrade))]
    private async Task UpgradeAsync()
    {
        if (IsEditorInstalled || await RunInstallAsync(acceptLicences: false))
        {
            await RunUpgradeAsync();
        }
    }

    /// <summary>
    /// Tries the install again after it failed or was cancelled, then carries on with the projects.
    /// </summary>
    /// <returns>A task that completes when the run has finished.</returns>
    [RelayCommand(CanExecute = nameof(CanRetry))]
    private async Task RetryInstallAsync()
    {
        if (await RunInstallAsync(acceptLicences: false))
        {
            await RunUpgradeAsync();
        }
    }

    /// <summary>
    /// Installs again with the module licence terms accepted, then carries on with the projects. Only the user's
    /// click runs this.
    /// </summary>
    /// <returns>A task that completes when the run has finished.</returns>
    [RelayCommand(CanExecute = nameof(IsIdle))]
    private async Task AcceptLicencesAsync()
    {
        if (await RunInstallAsync(acceptLicences: true))
        {
            await RunUpgradeAsync();
        }
    }

    /// <summary>
    /// Goes back to the project list from a stopped install or the licence question.
    /// </summary>
    [RelayCommand(CanExecute = nameof(IsIdle))]
    private void BackToProjects()
    {
        ErrorMessage = null;
        Step = UpdateStep.Projects;
    }

    /// <summary>
    /// Cancels the running install, or stops the upgrade run after the current project.
    /// </summary>
    [RelayCommand]
    private void Cancel()
    {
        if (_operation is null)
        {
            return;
        }

        _operation.Cancel();
        if (Step == UpdateStep.Upgrading)
        {
            IsCancelling = true;
            UpgradeStatusText = "Stopping after the current project…";
        }
        else
        {
            InstallStatusText = "Cancelling…";
        }
    }

    /// <summary>
    /// Finishes with the page and starts an update check so the tray refreshes.
    /// </summary>
    [RelayCommand]
    private void Done()
    {
        RequestCheckOnce();
        Resolved?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Pins a project to its editor: it leaves this list and is not offered patches until unpinned.
    /// </summary>
    /// <param name="project">The project.</param>
    /// <returns>A task that completes when the pin is saved.</returns>
    [RelayCommand(CanExecute = nameof(IsIdle))]
    private async Task PinAsync(ProjectChoiceViewModel project)
    {
        ArgumentNullException.ThrowIfNull(project);
        if (await SetPinnedAsync(project, true))
        {
            Projects.Remove(project);
            project.IsSelected = false;
            PinnedProjects.Add(project);
        }
    }

    /// <summary>
    /// Unpins a project, so it is offered this update again.
    /// </summary>
    /// <param name="project">The project.</param>
    /// <returns>A task that completes when the change is saved.</returns>
    [RelayCommand(CanExecute = nameof(IsIdle))]
    private async Task UnpinAsync(ProjectChoiceViewModel project)
    {
        ArgumentNullException.ThrowIfNull(project);
        if (await SetPinnedAsync(project, false))
        {
            PinnedProjects.Remove(project);
            Projects.Add(project);
            project.IsSelected = project.CanSelect;
        }
    }

    /// <summary>
    /// Hides the update until later.
    /// </summary>
    /// <param name="duration">How long to hide it.</param>
    /// <returns>A task that completes when the snooze is saved.</returns>
    [RelayCommand(CanExecute = nameof(IsIdle))]
    private async Task SnoozeAsync(SnoozeDuration duration)
    {
        OperationResult<SnoozeUpdateResponse> result = await _handlers.Snooze.HandleAsync(new SnoozeUpdateRequest(Update.Target, duration), CancellationToken.None);
        Finish(result.IsSuccess ? null : result.Error, "snooze");
    }

    /// <summary>
    /// Never offers this version again. A newer patch is still offered.
    /// </summary>
    /// <returns>A task that completes when the skip is saved.</returns>
    [RelayCommand(CanExecute = nameof(IsIdle))]
    private async Task SkipAsync()
    {
        OperationResult<SkipVersionResponse> result = await _handlers.Skip.HandleAsync(new SkipVersionRequest(Update.Target), CancellationToken.None);
        Finish(result.IsSuccess ? null : result.Error, "skip");
    }

    /// <summary>
    /// Opens the release notes in the default browser.
    /// </summary>
    [RelayCommand]
    private void OpenReleaseNotes()
    {
        Uri page = ReleaseNotesPage.For(Update.Target);
        if (!_urlLauncher.Open(page))
        {
            ErrorMessage = $"Could not open {page} in your browser.";
        }
    }

    private bool IsIdle()
    {
        return !IsBusy;
    }

    private bool CanRetry()
    {
        return !IsBusy && CanRetryInstall;
    }

    private bool CanUpgrade()
    {
        return !IsBusy && ChosenCount > 0;
    }

    private void Finish(OperationError? error, string action)
    {
        if (error is not null)
        {
            ErrorMessage = $"Could not {action} {Update.Target}: {error.Message}";
            return;
        }

        RequestCheckOnce();
        Resolved?.Invoke(this, EventArgs.Empty);
    }

    private async Task<bool> SetPinnedAsync(ProjectChoiceViewModel project, bool isPinned)
    {
        ErrorMessage = null;
        IsBusy = true;
        OperationResult<SetProjectPinnedResponse> result;
        try
        {
            result = await _handlers.SetProjectPinned.HandleAsync(new SetProjectPinnedRequest(project.Path, isPinned), CancellationToken.None);
        }
        finally
        {
            IsBusy = false;
        }

        if (!result.IsSuccess)
        {
            ErrorMessage = $"Could not {(isPinned ? "pin" : "unpin")} {project.Title}: {result.Error.Message}";
        }

        return result.IsSuccess;
    }

    private async Task<bool> RunInstallAsync(bool acceptLicences)
    {
        Step = UpdateStep.Install;
        ErrorMessage = null;
        CanRetryInstall = false;
        IsInstallIndeterminate = true;
        InstallPercent = 0;
        InstallStatusText = "Starting the install…";
        IsBusy = true;

        using CancellationTokenSource operation = new();
        _operation = operation;
        OperationResult<InstallPatchResponse> result;
        try
        {
            UiProgress<InstallProgress> progress = new(_dispatcher, ApplyInstallProgress);
            result = await _handlers.Install.HandleAsync(new InstallPatchRequest(Update.Target, null, acceptLicences, progress), operation.Token);
        }
        finally
        {
            _operation = null;
            IsBusy = false;
        }

        if (result.IsSuccess)
        {
            _upgradedFrom = result.Value.UpgradedFrom;
            IsEditorInstalled = true;
            return true;
        }

        switch (result.Error.Kind)
        {
            case ErrorKind.LicenceAcceptanceRequired:
                LicenceMessage = result.Error.Message;
                Step = UpdateStep.Licence;
                break;
            case ErrorKind.Cancelled:
                InstallStatusText = "The install was cancelled.";
                IsInstallIndeterminate = false;
                CanRetryInstall = true;
                break;
            case ErrorKind.CliNotFound:
                InstallStatusText = "The install did not start.";
                IsInstallIndeterminate = false;
                ErrorMessage = result.Error.Message;
                CanRetryInstall = true;
                break;
            default:
                InstallStatusText = "The install failed.";
                IsInstallIndeterminate = false;
                ErrorMessage = result.Error.Message;
                CanRetryInstall = true;
                break;
        }

        return false;
    }

    private async Task RunUpgradeAsync()
    {
        List<ProjectChoiceViewModel> chosen = Projects.Where(project => project.IsChosen).ToList();
        Progress.Clear();
        foreach (ProjectChoiceViewModel project in chosen)
        {
            Progress.Add(new ProjectProgressViewModel(project.Title, Update.Target));
        }

        ErrorMessage = null;
        IsCancelling = false;
        UpgradeStatusText = null;
        Step = UpdateStep.Upgrading;
        IsBusy = true;

        using CancellationTokenSource operation = new();
        _operation = operation;
        OperationResult<UpgradeProjectsResponse> result;
        try
        {
            UiProgress<ProjectUpgradeOutcome> progress = new(_dispatcher, ApplyProjectProgress);
            UpgradeProjectsRequest request = new(Update.Target, chosen.Select(project => project.MapToProjectUpgradeItem()).ToList(), progress);
            result = await _handlers.UpgradeProjects.HandleAsync(request, operation.Token);
        }
        finally
        {
            _operation = null;
        }

        if (!result.IsSuccess)
        {
            IsBusy = false;
            Step = UpdateStep.Projects;
            ErrorMessage = $"Could not start moving the projects: {result.Error.Message}";
            return;
        }

        foreach (ProjectUpgradeOutcome outcome in result.Value.Projects)
        {
            Progress[outcome.Index].Apply(outcome);
        }

        if (_removeOldSetting && !RemoveOldEditors)
        {
            EditorLines.Clear();
            EditorLines.Add("Kept the old editors, as you asked.");
        }
        else
        {
            UpgradeStatusText = OperatingSystem.IsWindows()
                ? "Checking whether old editors are still needed. Windows may ask you to allow Unity to remove one."
                : "Checking whether old editors are still needed…";
            await RemoveOldEditorsAsync(result.Value.ReplacedVersions);
        }

        ShowSummary(result.Value);
    }

    private void ApplyInstallProgress(InstallProgress progress)
    {
        if (_operation is null || Step != UpdateStep.Install)
        {
            // A late report after the install returned.
            return;
        }

        InstallStatusText = progress.MapToStatusText();
        IsInstallIndeterminate = progress.Percent is null;
        InstallPercent = progress.Percent ?? 0;
    }

    private void ApplyProjectProgress(ProjectUpgradeOutcome outcome)
    {
        if (outcome.Index >= 0 && outcome.Index < Progress.Count)
        {
            Progress[outcome.Index].Apply(outcome);
        }
    }

    private void OnProjectListChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        foreach (ProjectChoiceViewModel project in e.OldItems?.OfType<ProjectChoiceViewModel>() ?? [])
        {
            project.PropertyChanged -= OnProjectChanged;
        }

        foreach (ProjectChoiceViewModel project in e.NewItems?.OfType<ProjectChoiceViewModel>() ?? [])
        {
            project.PropertyChanged -= OnProjectChanged;
            project.PropertyChanged += OnProjectChanged;
        }

        RefreshChoices();
    }

    private void OnProjectChanged(object? sender, PropertyChangedEventArgs e)
    {
        RefreshChoices();
    }

    private void RefreshChoices()
    {
        List<ProjectChoiceViewModel> chosen = Projects.Where(project => project.IsChosen).ToList();
        ChosenCount = chosen.Count;
        ProjectCount = Projects.Count;
        ShowFullNote = chosen.Any(project => project.Mode == UpgradeMode.Full);
        AllPinned = _isLoaded && !IsBusy && Projects.Count == 0;
        HasPinned = PinnedProjects.Count > 0;
        PinnedHeader = PinnedProjects.Count == 1
            ? "1 pinned project is not offered this update"
            : $"{PinnedProjects.Count} pinned projects are not offered this update";

        List<EditorVersion> oldVersions = chosen
            .Select(project => project.Project.Version)
            .Where(version => version != Update.Target)
            .Distinct()
            .Order()
            .ToList();
        ShowRemoveOld = _removeOldSetting && oldVersions.Count > 0;
        RemoveOldText = oldVersions.Count switch
        {
            0 => null,
            1 => $"Remove Unity {oldVersions[0]} once no project uses it",
            _ => $"Remove Unity {string.Join(", ", oldVersions.Take(oldVersions.Count - 1))} and {oldVersions[^1]} once no project uses them",
        };

        OnPropertyChanged(nameof(AreAllSelected));
    }

    private async Task RemoveOldEditorsAsync(IReadOnlyList<EditorVersion> replaced)
    {
        EditorLines.Clear();
        List<EditorVersion> candidates = [.. replaced];
        if (_upgradedFrom is not null && !candidates.Contains(_upgradedFrom))
        {
            candidates.Add(_upgradedFrom);
        }

        foreach (EditorVersion version in candidates.Where(version => version != Update.Target).Order())
        {
            OperationResult<RemoveUnusedEditorResponse> removal = await _handlers.RemoveUnusedEditor.HandleAsync(
                new RemoveUnusedEditorRequest(version, Update.Target),
                CancellationToken.None);
            EditorLines.Add(removal.IsSuccess ? removal.Value.MapToSummaryText() : $"Kept Unity {version}: {removal.Error.Message}");
        }

        if (EditorLines.Count == 0)
        {
            EditorLines.Add("No project moved off an older editor, so there was nothing to remove.");
        }
    }

    private void ShowSummary(UpgradeProjectsResponse response)
    {
        UpgradedLines.Clear();
        SkippedLines.Clear();
        FailedLines.Clear();
        foreach (ProjectUpgradeOutcome outcome in response.Projects)
        {
            ObservableCollection<string> lines = outcome.Status switch
            {
                ProjectUpgradeStatus.Upgraded => UpgradedLines,
                ProjectUpgradeStatus.Failed => FailedLines,
                _ => SkippedLines,
            };
            lines.Add(outcome.MapToSummaryLine());
        }

        HasUpgraded = UpgradedLines.Count > 0;
        HasSkipped = SkippedLines.Count > 0;
        HasFailed = FailedLines.Count > 0;
        WasCancelled = response.WasCancelled;
        IsCancelling = false;
        UpgradeStatusText = null;
        IsBusy = false;
        Step = UpdateStep.Summary;
    }

    private void RequestCheckOnce()
    {
        if (_checkRequested)
        {
            return;
        }

        _checkRequested = true;
        _checkTrigger.RequestCheck();
    }
}
