using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UBumper.Abstractions.Updates.CheckForUpdates;
using UBumper.Abstractions.Updates.Monitoring;
using UBumper.Desktop.Services;
using UBumper.Desktop.ViewModels.UpdateFlow;
using UBumper.Domain.Versions;

namespace UBumper.Desktop.ViewModels.Main;

/// <summary>
/// The main window: a sidebar of release lines with a patch waiting and of new minor releases, and the page of the
/// one selected.
/// </summary>
internal sealed partial class MainViewModel : ObservableObject
{
    private readonly IUpdateViewModelFactory _pages;
    private readonly Func<MinorReleaseNotice, MinorNotificationViewModel> _createNews;
    private readonly IUpdateCheckTrigger _checkTrigger;
    private readonly ISettingsLauncher _settings;
    private readonly Dictionary<EditorVersion, int> _resolved = [];
    private readonly HashSet<ReleaseLine> _seenNews = [];
    private DateTimeOffset? _lastCheckedAt;
    private bool _wasChecking;
    private int _checksStarted;

    /// <summary>
    /// Initializes a new instance of the <see cref="MainViewModel"/> class.
    /// </summary>
    /// <param name="pages">Creates a release line's page.</param>
    /// <param name="createNews">Creates a minor release's page.</param>
    /// <param name="checkTrigger">Starts an update check.</param>
    /// <param name="settings">Opens the settings.</param>
    public MainViewModel(
        IUpdateViewModelFactory pages,
        Func<MinorReleaseNotice, MinorNotificationViewModel> createNews,
        IUpdateCheckTrigger checkTrigger,
        ISettingsLauncher settings)
    {
        _pages = pages;
        _createNews = createNews;
        _checkTrigger = checkTrigger;
        _settings = settings;
    }

    /// <summary>
    /// Gets the release lines with a patch waiting.
    /// </summary>
    public ObservableCollection<UpdateViewModel> Lines { get; } = [];

    /// <summary>
    /// Gets the new minor releases.
    /// </summary>
    public ObservableCollection<MinorNotificationViewModel> News { get; } = [];

    /// <summary>
    /// Gets or sets the selected release line.
    /// </summary>
    [ObservableProperty]
    public partial UpdateViewModel? SelectedLine { get; set; }

    /// <summary>
    /// Gets or sets the selected minor release.
    /// </summary>
    [ObservableProperty]
    public partial MinorNotificationViewModel? SelectedNews { get; set; }

    /// <summary>
    /// Gets or sets the page shown: an <see cref="UpdateViewModel"/>, a <see cref="MinorNotificationViewModel"/>, or
    /// <see langword="null"/> when there is nothing to show.
    /// </summary>
    [ObservableProperty]
    public partial object? CurrentPage { get; set; }

    /// <summary>
    /// Gets or sets the status line at the foot of the sidebar.
    /// </summary>
    [ObservableProperty]
    public partial string StatusText { get; set; } = UpdatesSnapshot.Empty.StatusText;

    /// <summary>
    /// Gets or sets a value indicating whether a check is running.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CheckNowCommand))]
    public partial bool IsChecking { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether there is nothing waiting, so the up-to-date page shows.
    /// </summary>
    [ObservableProperty]
    public partial bool IsEmpty { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether the News heading shows.
    /// </summary>
    [ObservableProperty]
    public partial bool HasNews { get; set; }

    /// <summary>
    /// Brings the window up to date with the tray. Lines that are gone are removed unless they are mid-run; new lines
    /// are added only from a finished check, and a line dealt with here stays away until a check that started after.
    /// </summary>
    /// <param name="snapshot">What the tray knows.</param>
    public void Refresh(UpdatesSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        StatusText = snapshot.StatusText;
        if (snapshot.IsChecking && !_wasChecking)
        {
            _checksStarted++;
        }

        _wasChecking = snapshot.IsChecking;
        IsChecking = snapshot.IsChecking;

        bool fresh = !snapshot.IsChecking && snapshot.CheckedAt != _lastCheckedAt;
        if (fresh)
        {
            _lastCheckedAt = snapshot.CheckedAt;
            foreach (EditorVersion target in _resolved.Where(entry => entry.Value < _checksStarted).Select(entry => entry.Key).ToList())
            {
                _resolved.Remove(target);
            }
        }

        foreach (UpdateViewModel line in Lines.ToList())
        {
            PatchUpdate? latest = snapshot.Updates.FirstOrDefault(update => update.Target == line.Update.Target);
            bool idle = line.IsProjectsStep && !line.IsBusy;
            if (latest is null && idle)
            {
                RemoveLine(line);
            }
            else if (latest is not null && fresh && idle && !SameProjects(latest, line.Update))
            {
                int index = Lines.IndexOf(line);
                bool wasSelected = ReferenceEquals(SelectedLine, line);
                RemoveLine(line);
                UpdateViewModel replacement = CreateLine(latest);
                Lines.Insert(Math.Min(index, Lines.Count), replacement);
                if (wasSelected)
                {
                    SelectedLine = replacement;
                }
            }
        }

        if (fresh)
        {
            foreach (PatchUpdate update in snapshot.Updates)
            {
                if (!_resolved.ContainsKey(update.Target) && Lines.All(line => line.Update.Target != update.Target))
                {
                    Lines.Add(CreateLine(update));
                }
            }
        }

        foreach (MinorNotificationViewModel news in News.Where(news => snapshot.MinorReleases.All(notice => notice.Line != news.Notice.Line)).ToList())
        {
            RemoveNews(news);
        }

        foreach (MinorReleaseNotice notice in snapshot.MinorReleases.Where(notice => !_seenNews.Contains(notice.Line) && News.All(news => news.Notice.Line != notice.Line)))
        {
            MinorNotificationViewModel news = _createNews(notice);
            news.Closed += OnNewsClosed;
            News.Add(news);
        }

        UpdateShape();
    }

    /// <summary>
    /// Selects a release line's page, or a minor release's, or the first page when neither is given or found.
    /// </summary>
    /// <param name="target">The patch whose line to show.</param>
    /// <param name="news">The minor release line to show.</param>
    public void Select(EditorVersion? target = null, ReleaseLine? news = null)
    {
        UpdateViewModel? line = target is null ? null : Lines.FirstOrDefault(candidate => candidate.Update.Target == target);
        MinorNotificationViewModel? notice = news is null ? null : News.FirstOrDefault(candidate => candidate.Notice.Line == news);
        if (line is not null)
        {
            SelectedLine = line;
        }
        else if (notice is not null)
        {
            SelectedNews = notice;
        }
        else if (CurrentPage is null)
        {
            SelectFirst();
        }
    }

    /// <summary>
    /// Called when the window has closed: stops any running work.
    /// </summary>
    public void OnClosed()
    {
        foreach (UpdateViewModel line in Lines)
        {
            line.OnClosed();
        }
    }

    private static bool SameProjects(PatchUpdate left, PatchUpdate right)
    {
        return left.Projects.Select(project => project.Path).Order(StringComparer.Ordinal)
                .SequenceEqual(right.Projects.Select(project => project.Path).Order(StringComparer.Ordinal), StringComparer.Ordinal)
            && left.PinnedProjects.Select(project => project.Path).Order(StringComparer.Ordinal)
                .SequenceEqual(right.PinnedProjects.Select(project => project.Path).Order(StringComparer.Ordinal), StringComparer.Ordinal)
            && left.IsTargetInstalled == right.IsTargetInstalled;
    }

    [RelayCommand(CanExecute = nameof(CanCheckNow))]
    private void CheckNow()
    {
        if (_checkTrigger.RequestCheck())
        {
            IsChecking = true;
            StatusText = "Checking for updates…";
        }
    }

    private bool CanCheckNow()
    {
        return !IsChecking;
    }

    [RelayCommand]
    private void OpenSettings()
    {
        _settings.Launch();
    }

    partial void OnSelectedLineChanged(UpdateViewModel? value)
    {
        if (value is null)
        {
            if (SelectedNews is null)
            {
                CurrentPage = null;
            }

            return;
        }

        SelectedNews = null;
        CurrentPage = value;
        _ = value.LoadCommand.ExecuteAsync(null);
    }

    partial void OnSelectedNewsChanged(MinorNotificationViewModel? value)
    {
        if (value is null)
        {
            if (SelectedLine is null)
            {
                CurrentPage = null;
            }

            return;
        }

        SelectedLine = null;
        CurrentPage = value;
        _ = value.OnShownAsync(CancellationToken.None);
    }

    private UpdateViewModel CreateLine(PatchUpdate update)
    {
        UpdateViewModel line = _pages.Create(update);
        line.Resolved += OnLineResolved;
        return line;
    }

    private void RemoveLine(UpdateViewModel line)
    {
        line.Resolved -= OnLineResolved;
        Lines.Remove(line);
        if (ReferenceEquals(SelectedLine, line))
        {
            SelectedLine = null;
        }
    }

    private void RemoveNews(MinorNotificationViewModel news)
    {
        news.Closed -= OnNewsClosed;
        News.Remove(news);
        if (ReferenceEquals(SelectedNews, news))
        {
            SelectedNews = null;
        }
    }

    private void OnLineResolved(object? sender, EventArgs e)
    {
        if (sender is UpdateViewModel line)
        {
            _resolved[line.Update.Target] = _checksStarted;
            RemoveLine(line);
            UpdateShape();
        }
    }

    private void OnNewsClosed(object? sender, NotificationClosedEventArgs e)
    {
        if (sender is MinorNotificationViewModel news)
        {
            _seenNews.Add(news.Notice.Line);
            RemoveNews(news);
            UpdateShape();
        }
    }

    private void UpdateShape()
    {
        HasNews = News.Count > 0;
        IsEmpty = Lines.Count == 0 && News.Count == 0;
        if (CurrentPage is null)
        {
            SelectFirst();
        }
    }

    private void SelectFirst()
    {
        if (Lines.Count > 0)
        {
            SelectedLine = Lines[0];
        }
        else if (News.Count > 0)
        {
            SelectedNews = News[0];
        }
    }
}
