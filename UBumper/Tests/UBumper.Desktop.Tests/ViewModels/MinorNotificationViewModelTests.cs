using Moq;
using UBumper.Abstractions.Updates.MarkMinorReleaseNotified;
using UBumper.Desktop.Tests.TestSupport;
using UBumper.Desktop.ViewModels;
using UBumper.Domain.Results;
using static UBumper.Desktop.Tests.TestSupport.TestData;

namespace UBumper.Desktop.Tests.ViewModels;

public sealed class MinorNotificationViewModelTests
{
    private readonly DesktopMocks _mocks = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task OnShownAsync_MarksTheNoticeOnce_WhenShownTwice()
    {
        // Arrange
        MinorNotificationViewModel popup = _mocks.Factory.CreateMinor(Minor("6000.5.1f1"));

        // Act
        await popup.OnShownAsync(Token);
        await popup.OnShownAsync(Token);

        // Assert
        _mocks.MarkNotified.Verify(
            handler => handler.HandleAsync(new MarkMinorReleaseNotifiedRequest(V("6000.5.1f1").ReleaseLine), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task OnShownAsync_TriesAgainNextTime_WhenMarkingFails()
    {
        // Arrange
        _mocks.MarkNotified
            .SetupSequence(handler => handler.HandleAsync(It.IsAny<MarkMinorReleaseNotifiedRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<MarkMinorReleaseNotifiedResponse>.Failure(ErrorKind.Failed, "disk full"))
            .ReturnsAsync(OperationResult<MarkMinorReleaseNotifiedResponse>.Success(new MarkMinorReleaseNotifiedResponse(V("6000.5.1f1").ReleaseLine)));
        MinorNotificationViewModel popup = _mocks.Factory.CreateMinor(Minor("6000.5.1f1"));

        // Act
        await popup.OnShownAsync(Token);
        string? error = popup.ErrorMessage;
        await popup.OnShownAsync(Token);

        // Assert
        Assert.Contains("disk full", error, StringComparison.Ordinal);
        _mocks.MarkNotified.Verify(handler => handler.HandleAsync(It.IsAny<MarkMinorReleaseNotifiedRequest>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    public void AcknowledgeCommand_Closes_WhenOkIsClicked()
    {
        // Arrange
        MinorNotificationViewModel popup = _mocks.Factory.CreateMinor(Minor("6000.5.1f1"));
        List<NotificationOutcome> outcomes = [];
        popup.Closed += (_, e) => outcomes.Add(e.Outcome);

        // Act
        popup.AcknowledgeCommand.Execute(null);

        // Assert
        Assert.Equal([NotificationOutcome.Dismissed], outcomes);
    }

    [Fact]
    public void OpenReleaseNotesCommand_OpensTheNewestReleasesPage_WhenClicked()
    {
        // Arrange
        MinorNotificationViewModel popup = _mocks.Factory.CreateMinor(Minor("6000.5.1f1"));

        // Act
        popup.OpenReleaseNotesCommand.Execute(null);

        // Assert
        _mocks.UrlLauncher.Verify(launcher => launcher.Open(new Uri("https://unity.com/releases/editor/whats-new/6000.5.1f1")), Times.Once);
    }

    [Fact]
    public void Title_NamesTheNewLine_WhenCreated()
    {
        // Act
        MinorNotificationViewModel popup = _mocks.Factory.CreateMinor(Minor("6000.5.1f1"));

        // Assert
        Assert.Equal("Unity 6000.5 is available", popup.Title);
    }
}
