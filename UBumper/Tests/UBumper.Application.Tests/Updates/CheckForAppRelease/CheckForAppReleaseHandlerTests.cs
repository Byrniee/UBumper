using Moq;
using UBumper.Abstractions.Updates.CheckForAppRelease;
using UBumper.Application.Updates.CheckForAppRelease;
using UBumper.Domain.AppReleases;
using UBumper.Domain.Preferences;
using UBumper.Domain.Results;
using UBumper.Domain.Updates;

namespace UBumper.Application.Tests.Updates.CheckForAppRelease;

public sealed class CheckForAppReleaseHandlerTests
{
    private readonly Mock<IPreferencesStore> _preferences = new();
    private readonly Mock<IUpdateStateStore> _state = new();
    private readonly Mock<IAppReleaseSource> _source = new();
    private readonly Mock<IRunningAppVersion> _running = new();
    private UserPreferences _stored = UserPreferences.Default;
    private UpdateState _updateState = UpdateState.Empty;

    public CheckForAppReleaseHandlerTests()
    {
        _preferences
            .Setup(store => store.LoadAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => OperationResult<UserPreferences>.Success(_stored));
        _state
            .Setup(store => store.LoadAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => OperationResult<UpdateState>.Success(_updateState));
        _running.Setup(running => running.Version).Returns(new AppVersion(1, 0, 0));
        Publish(new AppVersion(1, 1, 0));
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task HandleAsync_OffersTheReleaseAndAsksToNotify_WhenItIsNewer()
    {
        // Act
        OperationResult<CheckForAppReleaseResponse> result = await HandleAsync();

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(new AppVersion(1, 1, 0), result.Value.Release!.Version);
        Assert.Equal(new AppVersion(1, 0, 0), result.Value.Release.CurrentVersion);
        Assert.True(result.Value.ShouldNotify);
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(0, 9)]
    public async Task HandleAsync_OffersNothing_WhenTheRunningVersionIsCurrentOrNewer(int major, int minor)
    {
        // Arrange
        Publish(new AppVersion(major, minor, 0));

        // Act
        OperationResult<CheckForAppReleaseResponse> result = await HandleAsync();

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Null(result.Value.Release);
        Assert.False(result.Value.ShouldNotify);
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(0, true)]
    public async Task HandleAsync_NotifiesOnlyOncePerRelease_WhenOneWasAnnounced(int announcedMinor, bool expected)
    {
        // Arrange
        _updateState = UpdateState.Empty.WithNotifiedAppRelease(new AppVersion(1, announcedMinor, 0));

        // Act
        OperationResult<CheckForAppReleaseResponse> result = await HandleAsync();

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value.Release);
        Assert.Equal(expected, result.Value.ShouldNotify);
    }

    [Fact]
    public async Task HandleAsync_AsksGitHubNothing_WhenTheCheckIsTurnedOff()
    {
        // Arrange
        _stored = UserPreferences.Default with { NotifyAboutAppReleases = false };

        // Act
        OperationResult<CheckForAppReleaseResponse> result = await HandleAsync();

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Null(result.Value.Release);
        _source.Verify(source => source.GetLatestAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_Fails_WhenTheReleaseCannotBeRead()
    {
        // Arrange
        _source
            .Setup(source => source.GetLatestAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<AppRelease>.Failure(new OperationError(ErrorKind.Failed, "offline")));

        // Act
        OperationResult<CheckForAppReleaseResponse> result = await HandleAsync();

        // Assert
        Assert.False(result.IsSuccess);
    }

    private void Publish(AppVersion version)
    {
        AppRelease release = new(version, "notes", new Uri("https://github.com/Byrniee/UBumper/releases"), null);
        _source
            .Setup(source => source.GetLatestAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<AppRelease>.Success(release));
    }

    private Task<OperationResult<CheckForAppReleaseResponse>> HandleAsync()
    {
        CheckForAppReleaseHandler handler = new(
            new CheckForAppReleaseValidator(),
            _preferences.Object,
            _state.Object,
            _source.Object,
            _running.Object);
        return handler.HandleAsync(new CheckForAppReleaseRequest(), Token);
    }
}
