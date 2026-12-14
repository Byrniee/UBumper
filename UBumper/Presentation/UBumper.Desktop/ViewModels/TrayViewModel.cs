using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UBumper.Abstractions.Cli.CheckCliAvailable;
using UBumper.Abstractions.Platform;
using UBumper.Abstractions.Updates.CheckForAppRelease;
using UBumper.Abstractions.Updates.CheckForUpdates;
using UBumper.Abstractions.Updates.Monitoring;
using UBumper.Desktop.Mapping;
using UBumper.Desktop.Services;
using UBumper.Desktop.ViewModels.Main;
using UBumper.Domain.Results;

namespace UBumper.Desktop.ViewModels;

/// <summary>
/// The tray icon and its menu. Hears the background checks (on the UI thread), keeps the pending updates and
/// minor-release notices, and queues their popups.
/// </summary>
internal sealed partial class TrayViewModel : ObservableObject, IUpdateCheckObserver
{
    /// <summary>
    /// The longest error text shown in the menu.
    /// </summary>
    internal const int MaximumMenuTextLength = 80;

    /// <summary>
    /// The help page opened when the Unity CLI is missing or too old.
    /// </summary>
    internal static readonly Uri CliHelpPage = new("https://github.com/Byrniee/UBumper#requirements");

    private readonly IUpdateCheckTrigger _trigger;
    private readonly IUrlLauncher _urlLauncher;
    private readonly INotificationViewModelFactory _factory;
    private readonly ISettingsLauncher _settings;
    private readonly IMainWindowLauncher _mainWindow;
    private readonly TimeProvider _timeProvider;
    private readonly List<PatchUpdate> _updates = [];
    private readonly List<MinorReleaseNotice> _minorNotices = [];
    private IReadOnlyList<UpdateCheckProblem> _problems = [];
    private CheckCliAvailableResponse? _cli;
    private OperationError? _lastError;
    private DateTimeOffset? _lastCheckedAt;
    private AvailableAppRelease? _appRelease;

    /// <summary>
    /// Initializes a new instance of the <see cref="TrayViewModel"/> class.
    /// </summary>
    /// <param name="trigger">Asks for a check now.</param>
    /// <param name="urlLauncher">Opens the help page.</param>
    /// <param name="factory">Creates popups.</param>
    /// <param name="notifications">The popup queue.</param>
    /// <param name="settings">Opens the Settings window.</param>
    /// <param name="mainWindow">Opens the main window and keeps it up to date.</param>
    /// <param name="timeProvider">Gives the local time zone.</param>
    public TrayViewModel(
        IUpdateCheckTrigger trigger,
        IUrlLauncher urlLauncher,
        INotificationViewModelFactory factory,
        NotificationQueue notifications,
        ISettingsLauncher settings,
        IMainWindowLauncher mainWindow,
        TimeProvider timeProvider)
    {
        _trigger = trigger;
        _urlLauncher = urlLauncher;
        _factory = factory;
        _settings = settings;
        _mainWindow = mainWindow;
        _timeProvider = timeProvider;
        Notifications = notifications;
        Notifications.NotificationClosed += OnNotificationClosed;
        MenuEntries = BuildMenu();
    }

    /// <summary>
    /// Raised when the user picks Quit.
    /// </summary>
    public event EventHandler? QuitRequested;

    /// <summary>
    /// Gets the popup queue.
    /// </summary>
    public NotificationQueue Notifications { get; }

    /// <summary>
    /// Gets the pending patch updates, by release line.
    /// </summary>
    public IReadOnlyList<PatchUpdate> PendingUpdates => _updates;

    /// <summary>
    /// Gets what the status line says.
    /// </summary>
    [ObservableProperty]
    public partial TrayState State { get; private set; }

    /// <summary>
    /// Gets a value indicating whether a check is running.
    /// </summary>
    [ObservableProperty]
    public partial bool IsChecking { get; private set; }

    /// <summary>
    /// Gets the status line.
    /// </summary>
    [ObservableProperty]
    public partial string StatusText { get; private set; } = "Waiting for the first check…";

    /// <summary>
    /// Gets a value indicating whether patch updates are waiting, which changes the tray icon.
    /// </summary>
    [ObservableProperty]
    public partial bool HasPendingUpdates { get; private set; }

    /// <summary>
    /// Gets when the next check is due.
    /// </summary>
    [ObservableProperty]
    public partial DateTimeOffset? NextCheckAt { get; private set; }

    /// <summary>
    /// Gets the tray menu, rebuilt whenever it changes.
    /// </summary>
    [ObservableProperty]
    public partial IReadOnlyList<MenuEntry> MenuEntries { get; private set; }

    /// <inheritdoc />
    public void CheckStarted()
    {
        IsChecking = true;
        Refresh();
    }

    /// <inheritdoc />
    public void CheckCompleted(CheckForUpdatesResponse response, DateTimeOffset checkedAt)
    {
        IsChecking = false;
        _cli = null;
        _lastError = null;
        _lastCheckedAt = checkedAt;
        _problems = response.Problems;

        _updates.Clear();
        _updates.AddRange(response.Updates);
        HashSet<string> pendingKeys = response.Updates.Select(PatchNotificationViewModel.KeyFor).ToHashSet();
        Notifications.RemoveWhere(notification => notification is PatchNotificationViewModel && !pendingKeys.Contains(notification.Key));

        foreach (PatchUpdate update in response.Updates)
        {
            Notifications.Enqueue(_factory.CreatePatch(update));
        }

        foreach (MinorReleaseNotice notice in response.MinorReleases)
        {
            _minorNotices.RemoveAll(known => known.Line == notice.Line);
            _minorNotices.Add(notice);
            Notifications.Enqueue(_factory.CreateMinor(notice));
        }

        Refresh();
    }

    /// <inheritdoc />
    public void CheckFailed(OperationError error, DateTimeOffset failedAt)
    {
        IsChecking = false;
        _cli = null;
        _lastError = error;
        _lastCheckedAt = failedAt;
        Refresh();
    }

    /// <inheritdoc />
    public void CliUnavailable(CheckCliAvailableResponse availability)
    {
        IsChecking = false;
        _cli = availability;
        _lastError = null;
        Refresh();
    }

    /// <inheritdoc />
    public void AppReleaseChecked(CheckForAppReleaseResponse response)
    {
        ArgumentNullException.ThrowIfNull(response);

        _appRelease = response.Release;
        string? key = _appRelease is null ? null : AppReleaseNotificationViewModel.KeyFor(_appRelease);
        Notifications.RemoveWhere(notification => notification is AppReleaseNotificationViewModel && notification.Key != key);

        // The window hears of the release first, so the popup's Open button has a page to show.
        Refresh();
        if (_appRelease is not null && response.ShouldNotify)
        {
            Notifications.Enqueue(_factory.CreateAppRelease(_appRelease));
        }
    }

    /// <inheritdoc />
    public void NextCheckScheduled(DateTimeOffset dueAt)
    {
        NextCheckAt = dueAt;
    }

    private static string Shorten(string text)
    {
        string singleLine = text.ReplaceLineEndings(" ").Trim();
        return singleLine.Length <= MaximumMenuTextLength ? singleLine : singleLine[..(MaximumMenuTextLength - 1)] + "…";
    }

    /// <summary>
    /// Asks for a check now.
    /// </summary>
    [RelayCommand]
    private void CheckNow()
    {
        if (_trigger.RequestCheck())
        {
            IsChecking = true;
            Refresh();
        }
    }

    /// <summary>
    /// Opens the help page about installing the Unity CLI.
    /// </summary>
    [RelayCommand]
    private void OpenCliHelp()
    {
        _urlLauncher.Open(CliHelpPage);
    }

    /// <summary>
    /// Opens the main window at a patch update.
    /// </summary>
    /// <param name="update">The update.</param>
    [RelayCommand]
    private void ShowUpdate(PatchUpdate update)
    {
        _mainWindow.Show(update.Target);
    }

    /// <summary>
    /// Opens the main window at a minor release.
    /// </summary>
    /// <param name="notice">The notice.</param>
    [RelayCommand]
    private void ShowMinorNotice(MinorReleaseNotice notice)
    {
        _mainWindow.Show(news: notice.Line);
    }

    /// <summary>
    /// Opens the main window.
    /// </summary>
    [RelayCommand]
    private void ShowAppRelease()
    {
        _mainWindow.ShowAppRelease();
    }

    [RelayCommand]
    private void OpenMainWindow()
    {
        _mainWindow.Show();
    }

    /// <summary>
    /// Opens the Settings window.
    /// </summary>
    [RelayCommand]
    private void OpenSettings()
    {
        _settings.Launch();
    }

    /// <summary>
    /// Quits U-Bumper.
    /// </summary>
    [RelayCommand]
    private void Quit()
    {
        QuitRequested?.Invoke(this, EventArgs.Empty);
    }

    private void OnNotificationClosed(object? sender, NotificationClosedEventArgs e)
    {
        if (e.Outcome == NotificationOutcome.Resolved && sender is PatchNotificationViewModel patch)
        {
            _updates.RemoveAll(update => update.Target == patch.Update.Target);
            Refresh();
        }
    }

    private void Refresh()
    {
        State = WorkOutState();
        HasPendingUpdates = _updates.Count > 0;
        StatusText = WorkOutStatusText();
        MenuEntries = BuildMenu();
        _mainWindow.Refresh(new UpdatesSnapshot([.. _updates], [.. _minorNotices], StatusText, IsChecking, _lastCheckedAt)
        {
            AppRelease = _appRelease,
        });
    }

    private TrayState WorkOutState()
    {
        if (_cli is not null)
        {
            return _cli.Availability == CliAvailability.TooOld ? TrayState.CliTooOld : TrayState.CliNotFound;
        }

        if (_lastError is not null)
        {
            return TrayState.CheckFailed;
        }

        if (_lastCheckedAt is null)
        {
            return TrayState.Starting;
        }

        return _updates.Count > 0 ? TrayState.UpdatesAvailable : TrayState.UpToDate;
    }

    private string WorkOutStatusText()
    {
        if (IsChecking)
        {
            return "Checking for updates…";
        }

        return State switch
        {
            TrayState.UpToDate => $"Up to date (checked {LocalTime(_lastCheckedAt)})",
            TrayState.UpdatesAvailable => _updates.Count == 1 ? "1 update available" : $"{_updates.Count} updates available",
            TrayState.CliNotFound => "Unity CLI not found",
            TrayState.CliTooOld => $"Unity CLI {_cli?.Version} is too old (needs {_cli?.MinimumVersion} or later)",
            TrayState.CheckFailed => $"Last check failed ({LocalTime(_lastCheckedAt)})",
            _ => "Waiting for the first check…",
        };
    }

    private string LocalTime(DateTimeOffset? time)
    {
        if (time is not DateTimeOffset value)
        {
            return string.Empty;
        }

        return TimeZoneInfo.ConvertTime(value, _timeProvider.LocalTimeZone).ToString("HH:mm", CultureInfo.InvariantCulture);
    }

    private List<MenuEntry> BuildMenu()
    {
        List<MenuEntry> entries = [MenuEntry.Label("U-Bumper: " + StatusText)];
        if (!IsChecking && _lastError is not null)
        {
            entries.Add(MenuEntry.Label(Shorten(_lastError.Message), _lastError.Message));
        }
        else if (!IsChecking && _cli is null && _problems.Count > 0)
        {
            string lines = string.Join(", ", _problems.Select(problem => problem.Line?.ToString() ?? "new minor releases"));
            entries.Add(MenuEntry.Label(Shorten("Could not check " + lines), string.Join(Environment.NewLine, _problems.Select(problem => problem.Error.Message))));
        }

        if (_updates.Count > 0 || _minorNotices.Count > 0 || _appRelease is not null)
        {
            entries.Add(MenuEntry.Separator);
            foreach (PatchUpdate update in _updates)
            {
                entries.Add(new MenuEntry(update.MapToPatchNotification().MenuHeader, ShowUpdateCommand, update));
            }

            foreach (MinorReleaseNotice notice in _minorNotices)
            {
                entries.Add(new MenuEntry(notice.MapToMinorNotification().MenuHeader, ShowMinorNoticeCommand, notice));
            }

            if (_appRelease is not null)
            {
                entries.Add(new MenuEntry($"U-Bumper {_appRelease.Version} is available", ShowAppReleaseCommand));
            }
        }

        entries.Add(MenuEntry.Separator);
        entries.Add(new MenuEntry("Open U-Bumper", OpenMainWindowCommand));
        entries.Add(new MenuEntry("Check now", CheckNowCommand, IsEnabled: !IsChecking));
        if (_cli is not null)
        {
            entries.Add(new MenuEntry("How to install the Unity CLI…", OpenCliHelpCommand));
        }

        entries.Add(new MenuEntry("Settings…", OpenSettingsCommand));
        entries.Add(MenuEntry.Separator);
        entries.Add(new MenuEntry("Quit U-Bumper", QuitCommand));
        return entries;
    }
}
