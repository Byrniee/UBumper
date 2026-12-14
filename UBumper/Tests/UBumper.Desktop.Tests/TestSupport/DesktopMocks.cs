using Moq;
using UBumper.Abstractions.Handlers;
using UBumper.Abstractions.Platform;
using UBumper.Abstractions.Updates.MarkAppReleaseNotified;
using UBumper.Abstractions.Updates.MarkMinorReleaseNotified;
using UBumper.Abstractions.Updates.Monitoring;
using UBumper.Abstractions.Updates.SkipVersion;
using UBumper.Abstractions.Updates.SnoozeUpdate;
using UBumper.Desktop.Services;
using UBumper.Desktop.ViewModels;
using UBumper.Domain.Results;

namespace UBumper.Desktop.Tests.TestSupport;

/// <summary>
/// The mocked services the view models call, with successful defaults.
/// </summary>
internal sealed class DesktopMocks
{
    public DesktopMocks()
    {
        Snooze
            .Setup(handler => handler.HandleAsync(It.IsAny<SnoozeUpdateRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((SnoozeUpdateRequest request, CancellationToken _) =>
                OperationResult<SnoozeUpdateResponse>.Success(new SnoozeUpdateResponse(request.Target, DateTimeOffset.UnixEpoch)));
        Skip
            .Setup(handler => handler.HandleAsync(It.IsAny<SkipVersionRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((SkipVersionRequest request, CancellationToken _) =>
                OperationResult<SkipVersionResponse>.Success(new SkipVersionResponse(request.Version)));
        MarkNotified
            .Setup(handler => handler.HandleAsync(It.IsAny<MarkMinorReleaseNotifiedRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MarkMinorReleaseNotifiedRequest request, CancellationToken _) =>
                OperationResult<MarkMinorReleaseNotifiedResponse>.Success(new MarkMinorReleaseNotifiedResponse(request.Line)));
        MarkAppNotified
            .Setup(handler => handler.HandleAsync(It.IsAny<MarkAppReleaseNotifiedRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MarkAppReleaseNotifiedRequest request, CancellationToken _) =>
                OperationResult<MarkAppReleaseNotifiedResponse>.Success(new MarkAppReleaseNotifiedResponse(request.Version)));
        UrlLauncher.Setup(launcher => launcher.Open(It.IsAny<Uri>())).Returns(true);
        Trigger.Setup(trigger => trigger.RequestCheck()).Returns(true);
    }

    public Mock<IRequestHandler<SnoozeUpdateRequest, SnoozeUpdateResponse>> Snooze { get; } = new();

    public Mock<IRequestHandler<SkipVersionRequest, SkipVersionResponse>> Skip { get; } = new();

    public Mock<IRequestHandler<MarkMinorReleaseNotifiedRequest, MarkMinorReleaseNotifiedResponse>> MarkNotified { get; } = new();

    public Mock<IRequestHandler<MarkAppReleaseNotifiedRequest, MarkAppReleaseNotifiedResponse>> MarkAppNotified { get; } = new();

    public Mock<IMainWindowLauncher> MainWindow { get; } = new();

    public Mock<IUrlLauncher> UrlLauncher { get; } = new();

    public Mock<IUpdateCheckTrigger> Trigger { get; } = new();

    public Mock<ISettingsLauncher> Settings { get; } = new();

    public NotificationViewModelFactory Factory => new(Snooze.Object, MarkNotified.Object, MarkAppNotified.Object, MainWindow.Object, UrlLauncher.Object);

    public TrayViewModel CreateTray()
    {
        return new TrayViewModel(Trigger.Object, UrlLauncher.Object, Factory, new NotificationQueue(), Settings.Object, MainWindow.Object, new FixedTimeProvider());
    }
}
