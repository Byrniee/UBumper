using Moq;
using UBumper.Application.Releases;
using UBumper.Domain.Editors;
using UBumper.Domain.Releases;
using UBumper.Domain.Results;
using static UBumper.Application.Tests.TestSupport.TestData;

namespace UBumper.Application.Tests.Releases;

public sealed class ReleaseListReaderTests
{
    private readonly Mock<IEditorCatalog> _catalog = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetAllReleasesAsync_ReadsEveryPage_WhenTheListHasSeveralPages()
    {
        // Arrange
        _catalog
            .Setup(catalog => catalog.GetReleasesAsync(new ReleaseQuery(100, 0, null), It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<ReleasePage>.Success(new ReleasePage([Release("6000.3.30f1")], 100)));
        _catalog
            .Setup(catalog => catalog.GetReleasesAsync(new ReleaseQuery(100, 100, null), It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<ReleasePage>.Success(new ReleasePage([Release("2022.3.62f3")], null)));
        ReleaseListReader reader = new(_catalog.Object);

        // Act
        OperationResult<IReadOnlyList<ReleaseSummary>> result = await reader.GetAllReleasesAsync(Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal([V("6000.3.30f1"), V("2022.3.62f3")], result.Value.Select(release => release.Version));
    }

    [Fact]
    public async Task GetAllReleasesAsync_StopsAtThePageLimit_WhenPagingNeverEnds()
    {
        // Arrange
        _catalog
            .Setup(catalog => catalog.GetReleasesAsync(It.IsAny<ReleaseQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ReleaseQuery query, CancellationToken _) =>
                OperationResult<ReleasePage>.Success(new ReleasePage([Release("6000.3.30f1")], query.Offset + query.Limit)));
        ReleaseListReader reader = new(_catalog.Object);

        // Act
        OperationResult<IReadOnlyList<ReleaseSummary>> result = await reader.GetAllReleasesAsync(Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(ReleaseListReader.MaximumPages, result.Value.Count);
    }

    [Fact]
    public async Task GetAllReleasesAsync_Fails_WhenAPageCannotBeRead()
    {
        // Arrange
        _catalog
            .Setup(catalog => catalog.GetReleasesAsync(It.IsAny<ReleaseQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<ReleasePage>.Failure(ErrorKind.NetworkUnavailable, "offline"));
        ReleaseListReader reader = new(_catalog.Object);

        // Act
        OperationResult<IReadOnlyList<ReleaseSummary>> result = await reader.GetAllReleasesAsync(Token);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.NetworkUnavailable, result.Error.Kind);
    }
}
