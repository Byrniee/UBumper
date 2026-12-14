using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UBumper.Abstractions.Platform;
using UBumper.Abstractions.Updates.CheckForAppRelease;
using UBumper.Desktop.Mapping;
using UBumper.Desktop.ViewModels.ReleaseNotes;

namespace UBumper.Desktop.ViewModels.Main;

/// <summary>
/// The window's page about a newer U-Bumper: what changed, and a button to its download page. U-Bumper downloads
/// and installs nothing itself.
/// </summary>
internal sealed partial class AppReleaseViewModel : ObservableObject
{
    private readonly IUrlLauncher _urlLauncher;

    /// <summary>
    /// Initializes a new instance of the <see cref="AppReleaseViewModel"/> class.
    /// </summary>
    /// <param name="release">The newer release.</param>
    /// <param name="urlLauncher">Opens the download page.</param>
    public AppReleaseViewModel(AvailableAppRelease release, IUrlLauncher urlLauncher)
    {
        ArgumentNullException.ThrowIfNull(release);
        Release = release;
        Blocks = release.Notes.MapToReleaseNoteBlocks();
        _urlLauncher = urlLauncher;
    }

    /// <summary>
    /// Gets the release.
    /// </summary>
    public AvailableAppRelease Release { get; }

    /// <summary>
    /// Gets the name shown in the sidebar.
    /// </summary>
    public string SidebarText => $"U-Bumper {Release.Version}";

    /// <summary>
    /// Gets the page's heading.
    /// </summary>
    public string Title => $"U-Bumper {Release.Version} is available";

    /// <summary>
    /// Gets the running version and when the release was published.
    /// </summary>
    public string DetailText => Release.PublishedAt is DateTimeOffset published
        ? $"You have {Release.CurrentVersion} · Released {published.ToLocalTime().ToString("d MMM yyyy", CultureInfo.InvariantCulture)}"
        : $"You have {Release.CurrentVersion}";

    /// <summary>
    /// Gets the release notes.
    /// </summary>
    public IReadOnlyList<ReleaseNoteBlock> Blocks { get; }

    /// <summary>
    /// Gets a value indicating whether the release has notes to show.
    /// </summary>
    public bool HasNotes => Blocks.Count > 0;

    /// <summary>
    /// Gets or sets why the download page could not be opened.
    /// </summary>
    [ObservableProperty]
    public partial string? ErrorMessage { get; set; }

    [RelayCommand]
    private void Download()
    {
        ErrorMessage = _urlLauncher.Open(Release.Page) ? null : $"Could not open {Release.Page} in your browser.";
    }
}
