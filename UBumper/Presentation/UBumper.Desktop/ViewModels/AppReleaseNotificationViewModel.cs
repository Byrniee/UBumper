using CommunityToolkit.Mvvm.Input;
using UBumper.Abstractions.Handlers;
using UBumper.Abstractions.Platform;
using UBumper.Abstractions.Updates.CheckForAppRelease;
using UBumper.Abstractions.Updates.MarkAppReleaseNotified;
using UBumper.Desktop.Services;
using UBumper.Domain.Results;

namespace UBumper.Desktop.ViewModels;

/// <summary>
/// The popup about a newer U-Bumper. It is shown once for each release.
/// </summary>
internal sealed partial class AppReleaseNotificationViewModel : NotificationViewModel
{
    private readonly IRequestHandler<MarkAppReleaseNotifiedRequest, MarkAppReleaseNotifiedResponse> _markNotified;
    private readonly IMainWindowLauncher _mainWindow;
    private bool _isMarked;

    /// <summary>
    /// Initializes a new instance of the <see cref="AppReleaseNotificationViewModel"/> class.
    /// </summary>
    /// <param name="release">The newer release.</param>
    /// <param name="markNotified">Records that the popup was shown.</param>
    /// <param name="mainWindow">Opens the window.</param>
    /// <param name="urlLauncher">Opens web pages.</param>
    public AppReleaseNotificationViewModel(
        AvailableAppRelease release,
        IRequestHandler<MarkAppReleaseNotifiedRequest, MarkAppReleaseNotifiedResponse> markNotified,
        IMainWindowLauncher mainWindow,
        IUrlLauncher urlLauncher)
        : base(urlLauncher)
    {
        Release = release;
        _markNotified = markNotified;
        _mainWindow = mainWindow;
    }

    /// <summary>
    /// Gets the release.
    /// </summary>
    public AvailableAppRelease Release { get; }

    /// <inheritdoc />
    public override string Key => KeyFor(Release);

    /// <inheritdoc />
    public override string Title => $"U-Bumper {Release.Version} is available";

    /// <inheritdoc />
    public override string MenuHeader => Title;

    /// <inheritdoc />
    public override Uri ReleaseNotes => Release.Page;

    /// <inheritdoc />
    public override string DismissToolTip => "Close";

    /// <summary>
    /// Gets the line under the title.
    /// </summary>
    public string Detail => $"You have {Release.CurrentVersion}.";

    /// <summary>
    /// Gets the key of the popup about a release.
    /// </summary>
    /// <param name="release">The release.</param>
    /// <returns>The key.</returns>
    public static string KeyFor(AvailableAppRelease release)
    {
        return "app:" + release.Version;
    }

    /// <inheritdoc />
    public override async Task OnShownAsync(CancellationToken cancellationToken)
    {
        if (_isMarked)
        {
            return;
        }

        _isMarked = true;
        OperationResult<MarkAppReleaseNotifiedResponse> result = await _markNotified.HandleAsync(
            new MarkAppReleaseNotifiedRequest(Release.Version),
            cancellationToken);
        if (!result.IsSuccess)
        {
            // Try again the next time it is shown; the next check may announce it again meanwhile.
            _isMarked = false;
            ErrorMessage = $"Could not record that this notice was shown: {result.Error.Message}";
        }
    }

    [RelayCommand]
    private void Open()
    {
        _mainWindow.ShowAppRelease();
        Close(NotificationOutcome.Dismissed);
    }
}
