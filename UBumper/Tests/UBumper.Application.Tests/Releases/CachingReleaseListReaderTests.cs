using Moq;
using UBumper.Application.Releases;
using UBumper.Application.Tests.TestSupport;
using UBumper.Domain.Releases;
using UBumper.Domain.Results;
using static UBumper.Application.Tests.TestSupport.TestData;

namespace UBumper.Application.Tests.Releases;

public sealed class CachingReleaseListReaderTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 11, 9, 0, 0, TimeSpan.Zero);

    private readonly Mock<IReleaseListReader> _inner = new();
    private readonly FakeTimeProvider _time = new(Now);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetAllReleasesAsync_ReusesTheList_WhenItWasReadLessThan12HoursAgo()
    {
        // Arrange
        SetList(Release("6000.3.30f1"));
        using CachingReleaseListReader reader = new(_inner.Object, _time);
        await reader.GetAllReleasesAsync(Token);
        _time.UtcNow = Now + TimeSpan.FromHours(11);

        // Act
        OperationResult<IReadOnlyList<ReleaseSummary>> result = await reader.GetAllReleasesAsync(Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal([V("6000.3.30f1")], result.Value.Select(release => release.Version));
        _inner.Verify(inner => inner.GetAllReleasesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetAllReleasesAsync_ReadsTheListAgain_When12HoursHavePassed()
    {
        // Arrange
        SetList(Release("6000.3.30f1"));
        using CachingReleaseListReader reader = new(_inner.Object, _time);
        await reader.GetAllReleasesAsync(Token);
        SetList(Release("6000.3.31f1"));
        _time.UtcNow = Now + TimeSpan.FromHours(12);

        // Act
        OperationResult<IReadOnlyList<ReleaseSummary>> result = await reader.GetAllReleasesAsync(Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal([V("6000.3.31f1")], result.Value.Select(release => release.Version));
        _inner.Verify(inner => inner.GetAllReleasesAsync(It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    public async Task GetAllReleasesAsync_TriesAgainNextTime_WhenTheReadFails()
    {
        // Arrange
        _inner
            .Setup(inner => inner.GetAllReleasesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<IReadOnlyList<ReleaseSummary>>.Failure(ErrorKind.NetworkUnavailable, "offline"));
        using CachingReleaseListReader reader = new(_inner.Object, _time);
        OperationResult<IReadOnlyList<ReleaseSummary>> first = await reader.GetAllReleasesAsync(Token);
        SetList(Release("6000.3.30f1"));

        // Act
        OperationResult<IReadOnlyList<ReleaseSummary>> second = await reader.GetAllReleasesAsync(Token);

        // Assert
        Assert.False(first.IsSuccess);
        Assert.True(second.IsSuccess);
        _inner.Verify(inner => inner.GetAllReleasesAsync(It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    public async Task GetAllReleasesAsync_ReadsTheListAgain_WhenTheClockWentBackwards()
    {
        // Arrange
        SetList(Release("6000.3.30f1"));
        using CachingReleaseListReader reader = new(_inner.Object, _time);
        await reader.GetAllReleasesAsync(Token);
        _time.UtcNow = Now - TimeSpan.FromHours(1);

        // Act
        await reader.GetAllReleasesAsync(Token);

        // Assert
        _inner.Verify(inner => inner.GetAllReleasesAsync(It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    private void SetList(params ReleaseSummary[] releases)
    {
        _inner
            .Setup(inner => inner.GetAllReleasesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<IReadOnlyList<ReleaseSummary>>.Success(releases));
    }
}
