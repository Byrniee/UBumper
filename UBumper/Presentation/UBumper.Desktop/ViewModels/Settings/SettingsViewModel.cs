using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UBumper.Abstractions.Cli.CheckCliAvailable;
using UBumper.Abstractions.Platform;
using UBumper.Abstractions.Preferences.GetPreferences;
using UBumper.Abstractions.Preferences.UpdatePreferences;
using UBumper.Abstractions.Projects.SetProjectPinned;
using UBumper.Abstractions.Updates.ListHiddenUpdates;
using UBumper.Abstractions.Updates.Monitoring;
using UBumper.Abstractions.Updates.UnskipVersion;
using UBumper.Abstractions.Updates.UnsnoozeUpdate;
using UBumper.Desktop.Mapping;
using UBumper.Desktop.Services;
using UBumper.Desktop.Theming;
using UBumper.Domain.Preferences;
using UBumper.Domain.Results;

namespace UBumper.Desktop.ViewModels.Settings;

/// <summary>
/// The Settings window: every setting, the skipped and snoozed versions with a Restore button each, and an About
/// section. The settings are saved together by Save; Restore acts at once.
/// </summary>
internal sealed partial class SettingsViewModel : ObservableObject
{
    /// <summary>
    /// The GitHub repository.
    /// </summary>
    internal static readonly Uri RepositoryPage = new("https://github.com/Byrniee/UBumper");

    /// <summary>
    /// The README on GitHub.
    /// </summary>
    internal static readonly Uri ReadmePage = new("https://github.com/Byrniee/UBumper#readme");

    /// <summary>
    /// The poll intervals offered.
    /// </summary>
    internal static readonly IReadOnlyList<TimeSpan> PresetPollIntervals =
    [
        TimeSpan.FromHours(1),
        TimeSpan.FromHours(3),
        TimeSpan.FromHours(6),
        TimeSpan.FromHours(12),
        TimeSpan.FromDays(1),
        TimeSpan.FromDays(7),
    ];

    private readonly SettingsHandlers _handlers;
    private readonly IUrlLauncher _urlLauncher;
    private readonly IFolderLauncher _folderLauncher;
    private readonly TimeProvider _timeProvider;
    private readonly IAppearance _appearance;
    private readonly IUpdateCheckTrigger _checkTrigger;
    private UpdatePreferencesRequest? _saved;

    /// <summary>
    /// Initializes a new instance of the <see cref="SettingsViewModel"/> class.
    /// </summary>
    /// <param name="handlers">The use cases the window calls.</param>
    /// <param name="urlLauncher">Opens the GitHub pages.</param>
    /// <param name="folderLauncher">Opens the data folder.</param>
    /// <param name="dataFolderPath">The data folder's path.</param>
    /// <param name="isDataFolderOverridden">Whether the data folder is overridden for a manual test run.</param>
    /// <param name="appVersion">U-Bumper's version.</param>
    /// <param name="timeProvider">Gives the local time zone for snooze times.</param>
    /// <param name="appearance">Previews and applies the theme and accent colour.</param>
    /// <param name="checkTrigger">Starts a check after a project is unpinned.</param>
    public SettingsViewModel(
        SettingsHandlers handlers,
        IUrlLauncher urlLauncher,
        IFolderLauncher folderLauncher,
        string dataFolderPath,
        bool isDataFolderOverridden,
        string appVersion,
        TimeProvider timeProvider,
        IAppearance appearance,
        IUpdateCheckTrigger checkTrigger)
    {
        _handlers = handlers;
        _urlLauncher = urlLauncher;
        _folderLauncher = folderLauncher;
        _timeProvider = timeProvider;
        _appearance = appearance;
        _checkTrigger = checkTrigger;
        foreach (AccentOption option in AccentPalette.Presets)
        {
            AccentOptions.Add(option);
        }

        DataFolderPath = dataFolderPath;
        IsDataFolderOverridden = isDataFolderOverridden;
        AppVersion = appVersion;
        foreach (TimeSpan interval in PresetPollIntervals)
        {
            PollIntervals.Add(interval.MapToPollIntervalOption());
        }
    }

    /// <summary>
    /// Raised when the window should close.
    /// </summary>
    public event EventHandler? CloseRequested;

    /// <summary>
    /// Gets the poll intervals to choose from.
    /// </summary>
    public ObservableCollection<PollIntervalOption> PollIntervals { get; } = [];

    /// <summary>
    /// Gets the skipped and snoozed versions.
    /// </summary>
    public ObservableCollection<HiddenUpdateViewModel> HiddenUpdates { get; } = [];

    /// <summary>
    /// Gets the accent colours on offer.
    /// </summary>
    public ObservableCollection<AccentOption> AccentOptions { get; } = [];

    /// <summary>
    /// Gets the projects pinned to their editor.
    /// </summary>
    public ObservableCollection<PinnedProjectViewModel> PinnedProjects { get; } = [];

    /// <summary>
    /// Gets U-Bumper's version.
    /// </summary>
    public string AppVersion { get; }

    /// <summary>
    /// Gets the data folder's path.
    /// </summary>
    public string DataFolderPath { get; }

    /// <summary>
    /// Gets a value indicating whether the data folder is overridden with <c>UBUMPER_DATA_DIR</c>, as in a manual
    /// test run. Start at login then belongs to the installed copy and cannot be changed here.
    /// </summary>
    public bool IsDataFolderOverridden { get; }

    /// <summary>
    /// Gets a value indicating whether the start-at-login box can be changed: the settings are loaded and the data
    /// folder is not overridden.
    /// </summary>
    public bool CanChangeStartAtLogin => IsLoaded && !IsDataFolderOverridden;

    /// <summary>
    /// Gets what turning on start at login does on this operating system, or why it cannot be changed.
    /// </summary>
    public string StartAtLoginNote
    {
        get
        {
            if (IsDataFolderOverridden)
            {
                return "Unavailable while UBUMPER_DATA_DIR overrides the data folder, so a test run never changes the installed copy's start-at-login entry.";
            }

            return OperatingSystem.IsWindows()
                ? "Adds U-Bumper to your startup apps (the Run key of your Windows user)."
                : OperatingSystem.IsMacOS()
                    ? "Adds a LaunchAgent to ~/Library/LaunchAgents. It takes effect from your next login."
                    : "Adds ubumper.desktop to your autostart folder (~/.config/autostart).";
        }
    }

    /// <summary>
    /// Gets or sets how often to check.
    /// </summary>
    [ObservableProperty]
    public partial PollIntervalOption? SelectedPollInterval { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether old editors are removed once no project uses them.
    /// </summary>
    [ObservableProperty]
    public partial bool RemoveOldEditors { get; set; }

    /// <summary>
    /// Gets or sets the default upgrade mode: 0 for Quick, 1 for Full.
    /// </summary>
    [ObservableProperty]
    public partial int UpgradeModeIndex { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether U-Bumper starts at login.
    /// </summary>
    [ObservableProperty]
    public partial bool StartAtLogin { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether new minor releases are announced.
    /// </summary>
    [ObservableProperty]
    public partial bool NotifyAboutMinorReleases { get; set; }

    /// <summary>
    /// Gets or sets whether to tell the user about new releases of U-Bumper.
    /// </summary>
    [ObservableProperty]
    public partial bool NotifyAboutAppReleases { get; set; }

    /// <summary>
    /// Gets or sets the colour scheme. Changing it previews it at once; Cancel puts the saved one back.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsSystemTheme), nameof(IsLightTheme), nameof(IsDarkTheme))]
    public partial AppTheme SelectedTheme { get; set; }

    /// <summary>
    /// Gets or sets the accent colour. Changing it previews it at once; Cancel puts the saved one back.
    /// </summary>
    [ObservableProperty]
    public partial AccentOption? SelectedAccent { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether no project is pinned.
    /// </summary>
    [ObservableProperty]
    public partial bool HasNoPinnedProjects { get; private set; }

    /// <summary>
    /// Gets or sets a value indicating whether the theme follows the operating system. Bound to its option.
    /// </summary>
    public bool IsSystemTheme
    {
        get
        {
            return SelectedTheme == AppTheme.System;
        }

        set
        {
            if (value)
            {
                SelectedTheme = AppTheme.System;
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the theme is light. Bound to its option.
    /// </summary>
    public bool IsLightTheme
    {
        get
        {
            return SelectedTheme == AppTheme.Light;
        }

        set
        {
            if (value)
            {
                SelectedTheme = AppTheme.Light;
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the theme is dark. Bound to its option.
    /// </summary>
    public bool IsDarkTheme
    {
        get
        {
            return SelectedTheme == AppTheme.Dark;
        }

        set
        {
            if (value)
            {
                SelectedTheme = AppTheme.Dark;
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether the form differs from the saved settings.
    /// </summary>
    [ObservableProperty]
    public partial bool IsDirty { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the settings have been loaded, so they can be saved.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    [NotifyPropertyChangedFor(nameof(CanChangeStartAtLogin))]
    public partial bool IsLoaded { get; private set; }

    /// <summary>
    /// Gets a value indicating whether a save is running.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    public partial bool IsSaving { get; private set; }

    /// <summary>
    /// Gets the message shown when loading or saving the settings failed.
    /// </summary>
    [ObservableProperty]
    public partial string? ErrorMessage { get; private set; }

    /// <summary>
    /// Gets the message shown when the skipped and snoozed versions could not be listed or restored.
    /// </summary>
    [ObservableProperty]
    public partial string? HiddenUpdatesError { get; private set; }

    /// <summary>
    /// Gets a value indicating whether nothing is skipped or snoozed.
    /// </summary>
    [ObservableProperty]
    public partial bool HasNoHiddenUpdates { get; private set; }

    /// <summary>
    /// Gets the Unity CLI's version and status.
    /// </summary>
    [ObservableProperty]
    public partial string CliStatusText { get; private set; } = "Checking…";

    /// <summary>
    /// Called when the window has closed: puts back the saved theme and accent colour if a preview was not saved.
    /// </summary>
    public void OnClosed()
    {
        if (_saved is not null && (_saved.Theme != SelectedTheme || !string.Equals(_saved.AccentColour, SelectedAccent?.Hex, StringComparison.OrdinalIgnoreCase)))
        {
            _appearance.Apply(_saved.Theme, _saved.AccentColour);
        }
    }

    /// <summary>
    /// Loads the settings, the skipped and snoozed versions, and the Unity CLI's status.
    /// </summary>
    /// <returns>A task that completes once everything is loaded.</returns>
    [RelayCommand]
    private async Task LoadAsync()
    {
        OperationResult<GetPreferencesResponse> preferences = await _handlers.GetPreferences.HandleAsync(new GetPreferencesRequest(), CancellationToken.None);
        if (preferences.IsSuccess)
        {
            Show(preferences.Value.Preferences);
            IsLoaded = true;
        }
        else
        {
            ErrorMessage = "Could not load the settings: " + preferences.Error.Message;
        }

        await LoadHiddenUpdatesAsync();

        OperationResult<CheckCliAvailableResponse> cli = await _handlers.CheckCli.HandleAsync(new CheckCliAvailableRequest(), CancellationToken.None);
        CliStatusText = cli.IsSuccess ? cli.Value.MapToCliStatusText() : "Could not check: " + cli.Error.Message;
    }

    /// <summary>
    /// Saves the settings and closes the window. When saving fails, the window stays open with the error shown.
    /// </summary>
    /// <returns>A task that completes once the settings are saved or the save failed.</returns>
    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task SaveAsync()
    {
        if (!IsDirty)
        {
            CloseRequested?.Invoke(this, EventArgs.Empty);
            return;
        }

        IsSaving = true;
        ErrorMessage = null;
        try
        {
            OperationResult<UpdatePreferencesResponse> saved = await _handlers.UpdatePreferences.HandleAsync(this.MapToUpdatePreferencesRequest(), CancellationToken.None);
            if (!saved.IsSuccess)
            {
                ErrorMessage = saved.Error.Message;
                return;
            }

            bool appCheckChanged = _saved?.NotifyAboutAppReleases != saved.Value.Preferences.NotifyAboutAppReleases;
            Show(saved.Value.Preferences);
            if (appCheckChanged)
            {
                // A check now, so the new release appears or goes without waiting for the next one.
                _checkTrigger.RequestCheck();
            }
        }
        finally
        {
            IsSaving = false;
        }

        CloseRequested?.Invoke(this, EventArgs.Empty);
    }

    private bool CanSave()
    {
        return IsLoaded && !IsSaving;
    }

    /// <summary>
    /// Closes the window without saving.
    /// </summary>
    [RelayCommand]
    private void Cancel()
    {
        CloseRequested?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Offers a skipped or snoozed version again; a check then runs so it can come back at once.
    /// </summary>
    /// <param name="entry">The version.</param>
    /// <returns>A task that completes once it is restored.</returns>
    [RelayCommand]
    private async Task RestoreAsync(HiddenUpdateViewModel entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        HiddenUpdatesError = null;
        OperationError? error = entry.IsSnoozed
            ? (await _handlers.UnsnoozeUpdate.HandleAsync(new UnsnoozeUpdateRequest(entry.Version), CancellationToken.None)).Error
            : (await _handlers.UnskipVersion.HandleAsync(new UnskipVersionRequest(entry.Version), CancellationToken.None)).Error;
        if (error is not null && error.Kind != ErrorKind.NotFound)
        {
            HiddenUpdatesError = $"Could not restore {entry.Version}: {error.Message}";
            return;
        }

        // Not found means it was already restored, or its snooze ran out: either way it is gone from the list.
        HiddenUpdates.Remove(entry);
        HasNoHiddenUpdates = HiddenUpdates.Count == 0;
    }

    /// <summary>
    /// Opens the GitHub repository.
    /// </summary>
    /// <summary>
    /// Unpins a project, so it is offered patches again, and starts a check.
    /// </summary>
    /// <param name="entry">The pinned project.</param>
    /// <returns>A task that completes when the change is saved.</returns>
    [RelayCommand]
    private async Task UnpinAsync(PinnedProjectViewModel entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        HiddenUpdatesError = null;
        OperationResult<SetProjectPinnedResponse> result = await _handlers.SetProjectPinned.HandleAsync(new SetProjectPinnedRequest(entry.ProjectPath, false), CancellationToken.None);
        if (!result.IsSuccess)
        {
            HiddenUpdatesError = $"Could not unpin {entry.Name}: {result.Error.Message}";
            return;
        }

        PinnedProjects.Remove(entry);
        HasNoPinnedProjects = PinnedProjects.Count == 0;
        _checkTrigger.RequestCheck();
    }

    [RelayCommand]
    private void OpenRepository()
    {
        _urlLauncher.Open(RepositoryPage);
    }

    /// <summary>
    /// Opens the README on GitHub.
    /// </summary>
    [RelayCommand]
    private void OpenReadme()
    {
        _urlLauncher.Open(ReadmePage);
    }

    /// <summary>
    /// Opens the data folder in the file manager.
    /// </summary>
    [RelayCommand]
    private void OpenDataFolder()
    {
        _folderLauncher.Open(DataFolderPath);
    }

    private async Task LoadHiddenUpdatesAsync()
    {
        OperationResult<ListHiddenUpdatesResponse> hidden = await _handlers.ListHiddenUpdates.HandleAsync(new ListHiddenUpdatesRequest(), CancellationToken.None);
        HiddenUpdates.Clear();
        PinnedProjects.Clear();
        if (!hidden.IsSuccess)
        {
            HiddenUpdatesError = "Could not list the skipped and snoozed versions: " + hidden.Error.Message;
            HasNoHiddenUpdates = false;
            return;
        }

        foreach (HiddenUpdateViewModel entry in hidden.Value.MapToHiddenUpdateViewModels(_timeProvider.LocalTimeZone))
        {
            HiddenUpdates.Add(entry);
        }

        HasNoHiddenUpdates = HiddenUpdates.Count == 0;
        foreach (string path in hidden.Value.PinnedProjects)
        {
            PinnedProjects.Add(new PinnedProjectViewModel(path));
        }

        HasNoPinnedProjects = PinnedProjects.Count == 0;
    }

    /// <summary>
    /// Fills the form from saved settings and makes them the baseline the form is compared with.
    /// </summary>
    private void Show(UserPreferences preferences)
    {
        PollIntervalOption? option = PollIntervals.FirstOrDefault(candidate => candidate.Interval == preferences.PollInterval);
        if (option is null)
        {
            // An interval saved by hand or by an older version: keep it on offer so saving does not change it.
            option = preferences.PollInterval.MapToPollIntervalOption();
            int index = PollIntervals.TakeWhile(candidate => candidate.Interval < preferences.PollInterval).Count();
            PollIntervals.Insert(index, option);
        }

        SelectedPollInterval = option;
        RemoveOldEditors = preferences.RemoveOldEditors;
        UpgradeModeIndex = (int)preferences.DefaultUpgradeMode;
        StartAtLogin = preferences.StartAtLogin;
        NotifyAboutMinorReleases = preferences.NotifyAboutMinorReleases;
        NotifyAboutAppReleases = preferences.NotifyAboutAppReleases;
        SelectedTheme = preferences.Theme;
        AccentOption? accent = AccentOptions.FirstOrDefault(candidate => string.Equals(candidate.Hex, preferences.AccentColour, StringComparison.OrdinalIgnoreCase));
        if (accent is null)
        {
            // A colour set by hand in the settings file: keep it on offer so saving does not change it.
            accent = new AccentOption("Custom", preferences.AccentColour);
            AccentOptions.Add(accent);
        }

        SelectedAccent = accent;
        _saved = this.MapToUpdatePreferencesRequest();
        IsDirty = false;
    }

    private void UpdateDirty()
    {
        IsDirty = _saved is not null && this.MapToUpdatePreferencesRequest() != _saved;
    }

    partial void OnSelectedPollIntervalChanged(PollIntervalOption? value)
    {
        UpdateDirty();
    }

    partial void OnRemoveOldEditorsChanged(bool value)
    {
        UpdateDirty();
    }

    partial void OnUpgradeModeIndexChanged(int value)
    {
        UpdateDirty();
    }

    partial void OnStartAtLoginChanged(bool value)
    {
        UpdateDirty();
    }

    partial void OnNotifyAboutAppReleasesChanged(bool value)
    {
        UpdateDirty();
    }

    partial void OnNotifyAboutMinorReleasesChanged(bool value)
    {
        UpdateDirty();
    }

    partial void OnSelectedThemeChanged(AppTheme value)
    {
        UpdateDirty();
        PreviewAppearance();
    }

    partial void OnSelectedAccentChanged(AccentOption? value)
    {
        UpdateDirty();
        PreviewAppearance();
    }

    private void PreviewAppearance()
    {
        if (_saved is not null && SelectedAccent is not null)
        {
            _appearance.Apply(SelectedTheme, SelectedAccent.Hex);
        }
    }
}
