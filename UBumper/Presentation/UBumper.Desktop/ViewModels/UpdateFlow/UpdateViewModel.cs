using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UBumper.Abstractions.Editors.InstallPatch;
using UBumper.Abstractions.Editors.RemoveUnusedEditor;
using UBumper.Abstractions.Platform;
using UBumper.Abstractions.Preferences.GetPreferences;
using UBumper.Abstractions.Projects.FindOpenProjects;
using UBumper.Abstractions.Projects.UpgradeProjects;
using UBumper.Abstractions.Updates.CheckForUpdates;
using UBumper.Abstractions.Updates.Monitoring;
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
/// The Update window: (1) install the new editor, (2) choose the projects and Quick or Full, (3) move them,
/// (4) a summary, with the old editor removed when the settings allow it.
/// </summary>
internal sealed partial class UpdateViewModel : ObservableObject
{
    private readonly UpdateFlowHandlers _handlers;
    private readonly IUpdateCheckTrigger _checkTrigger;
    private readonly IUrlLauncher _urlLauncher;
    private readonly IUiDispatcher _dispatcher;
    private CancellationTokenSource? _operation;
    private EditorVersion? _upgradedFrom;
    private bool _checkRequested;

    /// <summary>
    /// Initializes a new instance of the <see cref="UpdateViewModel"/> class.
    /// </summary>
    /// <param name="update">The update to install.</param>
    /// <param name="handlers">The use cases the window calls.</param>
    /// <param name="checkTrigger">Starts a new update check when the window is done.</param>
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
        Step = update.IsTargetInstalled ? UpdateStep.Projects : UpdateStep.Install;
        InstallStatusText = "Starting the install…";
        IsInstallIndeterminate = true;
    }

    /// <summary>
    /// Raised when the window should close.
    /// </summary>
    public event EventHandler? CloseRequested;

    /// <summary>
    /// Gets the update.
    /// </summary>
    public PatchUpdate Update { get; }

    /// <summary>
    /// Gets the window title.
    /// </summary>
    public string Title => $"Update to Unity {Update.Target}";

    /// <summary>
    /// Gets the release line text, such as <c>6000.3 line</c>.
    /// </summary>
    public string LineText => $"{Update.Line} line";

    /// <summary>
    /// Gets the projects to choose from.
    /// </summary>
    public ObservableCollection<ProjectChoiceViewModel> Projects { get; } = [];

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
    /// Gets or sets the page shown.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsInstallStep), nameof(IsLicenceStep), nameof(IsProjectsStep), nameof(IsUpgradingStep), nameof(IsSummaryStep), nameof(CancelText))]
    public partial UpdateStep Step { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether work is running.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CancelText))]
    [NotifyCanExecuteChangedFor(nameof(UpgradeCommand), nameof(RetryInstallCommand), nameof(AcceptLicencesCommand))]
    public partial bool IsBusy { get; set; }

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
    /// Gets or sets the status line under the Upgrading page's list.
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
    /// Gets a value indicating whether the Install page shows.
    /// </summary>
    public bool IsInstallStep => Step == UpdateStep.Install;

    /// <summary>
    /// Gets a value indicating whether the licence page shows.
    /// </summary>
    public bool IsLicenceStep => Step == UpdateStep.Licence;

    /// <summary>
    /// Gets a value indicating whether the Projects page shows.
    /// </summary>
    public bool IsProjectsStep => Step == UpdateStep.Projects;

    /// <summary>
    /// Gets a value indicating whether the Upgrading page shows.
    /// </summary>
    public bool IsUpgradingStep => Step == UpdateStep.Upgrading;

    /// <summary>
    /// Gets a value indicating whether the Summary page shows.
    /// </summary>
    public bool IsSummaryStep => Step == UpdateStep.Summary;

    /// <summary>
    /// Gets the Cancel button's text: Cancel while work runs, Close otherwise.
    /// </summary>
    public string CancelText => IsBusy && Step is UpdateStep.Install or UpdateStep.Upgrading ? "Cancel" : "Close";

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
    /// Starts the flow: installs the editor, or goes straight to the projects when it is installed already.
    /// </summary>
    /// <returns>A task that completes when the first page is ready.</returns>
    [RelayCommand]
    private Task StartAsync()
    {
        return Update.IsTargetInstalled ? EnterProjectsAsync() : RunInstallAsync(acceptLicences: false);
    }

    /// <summary>
    /// Tries the install again after it failed or was cancelled.
    /// </summary>
    /// <returns>A task that completes when the install has finished.</returns>
    [RelayCommand(CanExecute = nameof(CanRetry))]
    private Task RetryInstallAsync()
    {
        return RunInstallAsync(acceptLicences: false);
    }

    /// <summary>
    /// Installs again with the module licence terms accepted. Only the user's click runs this.
    /// </summary>
    /// <returns>A task that completes when the install has finished.</returns>
    [RelayCommand(CanExecute = nameof(IsIdle))]
    private Task AcceptLicencesAsync()
    {
        return RunInstallAsync(acceptLicences: true);
    }

    /// <summary>
    /// Moves the ticked projects, then removes the old editor if allowed, then shows the summary.
    /// </summary>
    /// <returns>A task that completes when the summary shows.</returns>
    [RelayCommand(CanExecute = nameof(CanUpgrade))]
    private async Task UpgradeAsync()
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

        UpgradeStatusText = "Checking whether old editors are still needed…";
        await RemoveOldEditorsAsync(result.Value.ReplacedVersions);
        ShowSummary(result.Value);
    }

    /// <summary>
    /// Cancels the running install or upgrade run, or closes the window when nothing runs.
    /// </summary>
    [RelayCommand]
    private void Cancel()
    {
        if (_operation is not null)
        {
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

            return;
        }

        CloseRequested?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Closes the window and starts an update check so the tray refreshes.
    /// </summary>
    [RelayCommand]
    private void Done()
    {
        RequestCheckOnce();
        CloseRequested?.Invoke(this, EventArgs.Empty);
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
        return !IsBusy && Projects.Any(project => project.IsChosen);
    }

    private async Task RunInstallAsync(bool acceptLicences)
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
            await EnterProjectsAsync();
            return;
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

    private async Task EnterProjectsAsync()
    {
        Step = UpdateStep.Projects;
        ErrorMessage = null;
        IsBusy = true;
        foreach (ProjectChoiceViewModel project in Projects)
        {
            project.PropertyChanged -= OnProjectChanged;
        }

        Projects.Clear();

        OperationResult<GetPreferencesResponse> preferences = await _handlers.Preferences.HandleAsync(new GetPreferencesRequest(), CancellationToken.None);
        UpgradeMode mode = preferences.IsSuccess ? preferences.Value.Preferences.DefaultUpgradeMode : UpgradeMode.Quick;

        List<string> paths = Update.Projects.Select(project => project.Path).ToList();
        OperationResult<FindOpenProjectsResponse> open = await _handlers.FindOpenProjects.HandleAsync(new FindOpenProjectsRequest(paths), CancellationToken.None);
        HashSet<string> openPaths = open.IsSuccess ? [.. open.Value.OpenProjectPaths] : [];
        if (!open.IsSuccess)
        {
            ErrorMessage = $"Could not check which projects are open in Unity ({open.Error.Message}). A project that is open is still skipped when the update runs.";
        }

        foreach (UnityProject project in Update.Projects)
        {
            ProjectChoiceViewModel choice = new(project, mode, openPaths.Contains(project.Path));
            choice.PropertyChanged += OnProjectChanged;
            Projects.Add(choice);
        }

        IsBusy = false;
        RefreshChoices();
    }

    private void OnProjectChanged(object? sender, PropertyChangedEventArgs e)
    {
        RefreshChoices();
    }

    private void RefreshChoices()
    {
        ShowFullNote = Projects.Any(project => project.IsChosen && project.Mode == UpgradeMode.Full);
        UpgradeCommand.NotifyCanExecuteChanged();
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
