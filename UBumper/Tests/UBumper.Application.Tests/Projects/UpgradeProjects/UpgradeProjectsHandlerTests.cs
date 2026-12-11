using Moq;
using UBumper.Abstractions.Projects.UpgradeProjects;
using UBumper.Application.Projects.UpgradeProjects;
using UBumper.Application.Tests.TestSupport;
using UBumper.Domain.Editors;
using UBumper.Domain.Preferences;
using UBumper.Domain.Projects;
using UBumper.Domain.Releases;
using UBumper.Domain.Results;
using UBumper.Domain.Versions;
using static UBumper.Application.Tests.TestSupport.TestData;

namespace UBumper.Application.Tests.Projects.UpgradeProjects;

public sealed class UpgradeProjectsHandlerTests
{
    private static readonly EditorVersion Target = V("6000.3.30f1");

    private readonly Mock<IProjectRegistry> _registry = new();
    private readonly Mock<IProjectVersionFile> _versionFile = new();
    private readonly Mock<IProjectUpgrader> _upgrader = new();
    private readonly Mock<IEditorCatalog> _catalog = new();
    private readonly List<string> _calls = [];

    public UpgradeProjectsHandlerTests()
    {
        GivenRunning();
        _versionFile
            .Setup(file => file.ReadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<ProjectVersion>.Success(new ProjectVersion(V("6000.3.27f2"), "aaa")));
        _versionFile
            .Setup(file => file.WriteAsync(It.IsAny<string>(), It.IsAny<EditorVersion>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback((string path, EditorVersion _, string _, CancellationToken _) => _calls.Add("quick " + path))
            .ReturnsAsync(OperationResult.Success());
        _upgrader
            .Setup(upgrader => upgrader.UpgradeAsync(It.IsAny<string>(), It.IsAny<EditorVersion>(), It.IsAny<CancellationToken>()))
            .Callback((string path, EditorVersion _, CancellationToken _) => _calls.Add("full " + path))
            .ReturnsAsync(OperationResult.Success());
        _catalog
            .Setup(catalog => catalog.GetReleaseInfoAsync(Target, It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<ReleaseInfo>.Success(new ReleaseInfo(Target, "c0ffee123456", "LTS", null, null)));
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task HandleAsync_MovesEachProjectInOrderWithItsMode_WhenNothingIsOpen()
    {
        // Arrange
        UpgradeProjectsHandler handler = CreateHandler();

        // Act
        OperationResult<UpgradeProjectsResponse> result = await handler.HandleAsync(
            Request(Item("A", UpgradeMode.Quick), Item("B", UpgradeMode.Full), Item("C", UpgradeMode.Quick)),
            Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.All(result.Value.Projects, outcome => Assert.Equal(ProjectUpgradeStatus.Upgraded, outcome.Status));
        Assert.Equal(["quick C:/Projects/A", "full C:/Projects/B", "quick C:/Projects/C"], _calls);
        Assert.False(result.Value.WasCancelled);
        Assert.Equal([V("6000.3.27f2")], result.Value.ReplacedVersions);
    }

    [Fact]
    public async Task HandleAsync_WritesTheTargetAndItsChangeset_WhenQuick()
    {
        // Arrange
        UpgradeProjectsHandler handler = CreateHandler();

        // Act
        await handler.HandleAsync(Request(Item("A", UpgradeMode.Quick), Item("B", UpgradeMode.Quick)), Token);

        // Assert
        _versionFile.Verify(file => file.WriteAsync("C:/Projects/A", Target, "c0ffee123456", It.IsAny<CancellationToken>()), Times.Once);
        _catalog.Verify(catalog => catalog.GetReleaseInfoAsync(Target, It.IsAny<CancellationToken>()), Times.Once);
        _upgrader.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_SkipsAProjectOpenInARunningEditor_WhenItIsOpen()
    {
        // Arrange
        GivenRunning(new RunningEditor(12345, "C:/Projects/B/", V("6000.3.27f2")));
        UpgradeProjectsHandler handler = CreateHandler();

        // Act
        OperationResult<UpgradeProjectsResponse> result = await handler.HandleAsync(
            Request(Item("A", UpgradeMode.Quick), Item("B", UpgradeMode.Full)),
            Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(ProjectUpgradeStatus.Upgraded, result.Value.Projects[0].Status);
        Assert.Equal(ProjectUpgradeStatus.Skipped, result.Value.Projects[1].Status);
        Assert.Contains("open in Unity", result.Value.Projects[1].Reason, StringComparison.Ordinal);
        _upgrader.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_GoesOnWithTheRest_WhenOneProjectFails()
    {
        // Arrange
        _upgrader
            .Setup(upgrader => upgrader.UpgradeAsync("C:/Projects/A", It.IsAny<EditorVersion>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult.Failure(ErrorKind.Failed, "Compilation failed"));
        UpgradeProjectsHandler handler = CreateHandler();

        // Act
        OperationResult<UpgradeProjectsResponse> result = await handler.HandleAsync(
            Request(Item("A", UpgradeMode.Full), Item("B", UpgradeMode.Full)),
            Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(ProjectUpgradeStatus.Failed, result.Value.Projects[0].Status);
        Assert.Equal("Compilation failed", result.Value.Projects[0].Reason);
        Assert.Equal(ProjectUpgradeStatus.Upgraded, result.Value.Projects[1].Status);
    }

    [Fact]
    public async Task HandleAsync_FailsOnlyQuickProjects_WhenTheChangesetCannotBeRead()
    {
        // Arrange
        _catalog
            .Setup(catalog => catalog.GetReleaseInfoAsync(Target, It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<ReleaseInfo>.Failure(ErrorKind.NetworkUnavailable, "offline"));
        UpgradeProjectsHandler handler = CreateHandler();

        // Act
        OperationResult<UpgradeProjectsResponse> result = await handler.HandleAsync(
            Request(Item("A", UpgradeMode.Quick), Item("B", UpgradeMode.Full)),
            Token);

        // Assert
        Assert.Equal(ProjectUpgradeStatus.Failed, result.Value!.Projects[0].Status);
        Assert.Contains("offline", result.Value.Projects[0].Reason, StringComparison.Ordinal);
        Assert.Equal(ProjectUpgradeStatus.Upgraded, result.Value.Projects[1].Status);
        _versionFile.Verify(file => file.WriteAsync(It.IsAny<string>(), It.IsAny<EditorVersion>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData("6000.3.30f1", "already on")]
    [InlineData("6000.3.31f1", "newer than")]
    [InlineData("6000.0.62f1", "not in the 6000.3 line")]
    public async Task HandleAsync_SkipsTheProject_WhenItsActualVersionNeedsNoMove(string actual, string reason)
    {
        // Arrange
        _versionFile
            .Setup(file => file.ReadAsync("C:/Projects/A", It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<ProjectVersion>.Success(new ProjectVersion(V(actual), null)));
        UpgradeProjectsHandler handler = CreateHandler();

        // Act
        OperationResult<UpgradeProjectsResponse> result = await handler.HandleAsync(Request(Item("A", UpgradeMode.Full)), Token);

        // Assert
        Assert.Equal(ProjectUpgradeStatus.Skipped, result.Value!.Projects[0].Status);
        Assert.Contains(reason, result.Value.Projects[0].Reason, StringComparison.Ordinal);
        Assert.Empty(result.Value.ReplacedVersions);
        _upgrader.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_Fails_WhenTheProjectVersionFileCannotBeRead()
    {
        // Arrange
        _versionFile
            .Setup(file => file.ReadAsync("C:/Projects/A", It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<ProjectVersion>.Failure(ErrorKind.NotFound, "missing"));
        UpgradeProjectsHandler handler = CreateHandler();

        // Act
        OperationResult<UpgradeProjectsResponse> result = await handler.HandleAsync(Request(Item("A", UpgradeMode.Quick), Item("B", UpgradeMode.Quick)), Token);

        // Assert
        Assert.Equal(ProjectUpgradeStatus.Failed, result.Value!.Projects[0].Status);
        Assert.Equal(ProjectUpgradeStatus.Upgraded, result.Value.Projects[1].Status);
    }

    [Fact]
    public async Task HandleAsync_StopsBetweenProjectsAndFinishesTheCurrentOne_WhenCancelled()
    {
        // Arrange
        using CancellationTokenSource source = new();
        _upgrader
            .Setup(upgrader => upgrader.UpgradeAsync("C:/Projects/A", It.IsAny<EditorVersion>(), It.IsAny<CancellationToken>()))
            .Returns(async (string _, EditorVersion _, CancellationToken token) =>
            {
                await source.CancelAsync();
                Assert.False(token.IsCancellationRequested);
                return OperationResult.Success();
            });
        UpgradeProjectsHandler handler = CreateHandler();

        // Act
        OperationResult<UpgradeProjectsResponse> result = await handler.HandleAsync(
            Request(Item("A", UpgradeMode.Full), Item("B", UpgradeMode.Full), Item("C", UpgradeMode.Quick)),
            source.Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.True(result.Value.WasCancelled);
        Assert.Equal(ProjectUpgradeStatus.Upgraded, result.Value.Projects[0].Status);
        Assert.Equal(ProjectUpgradeStatus.NotStarted, result.Value.Projects[1].Status);
        Assert.Equal(ProjectUpgradeStatus.NotStarted, result.Value.Projects[2].Status);
        _upgrader.Verify(upgrader => upgrader.UpgradeAsync("C:/Projects/B", It.IsAny<EditorVersion>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_ReportsEachProjectsProgress_WhenRunning()
    {
        // Arrange
        RecordingProgress<ProjectUpgradeOutcome> progress = new();
        UpgradeProjectsHandler handler = CreateHandler();

        // Act
        await handler.HandleAsync(new UpgradeProjectsRequest(Target, [Item("A", UpgradeMode.Quick), Item("B", UpgradeMode.Full)], progress), Token);

        // Assert
        Assert.Equal(
            [(0, ProjectUpgradeStatus.Upgrading), (0, ProjectUpgradeStatus.Upgraded), (1, ProjectUpgradeStatus.Upgrading), (1, ProjectUpgradeStatus.Upgraded)],
            progress.Reports.Select(report => (report.Index, report.Status)));
    }

    [Fact]
    public async Task HandleAsync_FailsWithoutMovingAnything_WhenTheRunningEditorsCannotBeListed()
    {
        // Arrange
        _registry
            .Setup(registry => registry.GetRunningEditorsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<IReadOnlyList<RunningEditor>>.Failure(ErrorKind.CliNotFound, "no unity"));
        UpgradeProjectsHandler handler = CreateHandler();

        // Act
        OperationResult<UpgradeProjectsResponse> result = await handler.HandleAsync(Request(Item("A", UpgradeMode.Quick)), Token);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.CliNotFound, result.Error.Kind);
        Assert.Empty(_calls);
    }

    [Fact]
    public async Task HandleAsync_FailsValidation_WhenNoProjectIsGiven()
    {
        // Arrange
        UpgradeProjectsHandler handler = CreateHandler();

        // Act
        OperationResult<UpgradeProjectsResponse> result = await handler.HandleAsync(Request(), Token);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.InvalidRequest, result.Error.Kind);
    }

    [Fact]
    public async Task HandleAsync_FailsValidation_WhenAProjectIsListedTwice()
    {
        // Arrange
        UpgradeProjectsHandler handler = CreateHandler();

        // Act
        OperationResult<UpgradeProjectsResponse> result = await handler.HandleAsync(
            Request(Item("A", UpgradeMode.Quick), new ProjectUpgradeItem("C:/Projects/A/", "A again", UpgradeMode.Full)),
            Token);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.InvalidRequest, result.Error.Kind);
        Assert.Empty(_calls);
    }

    private static ProjectUpgradeItem Item(string title, UpgradeMode mode)
    {
        return new ProjectUpgradeItem("C:/Projects/" + title, title, mode);
    }

    private static UpgradeProjectsRequest Request(params ProjectUpgradeItem[] items)
    {
        return new UpgradeProjectsRequest(Target, items, null);
    }

    private UpgradeProjectsHandler CreateHandler()
    {
        return new UpgradeProjectsHandler(new UpgradeProjectsValidator(), _registry.Object, _versionFile.Object, _upgrader.Object, _catalog.Object);
    }

    private void GivenRunning(params RunningEditor[] editors)
    {
        _registry
            .Setup(registry => registry.GetRunningEditorsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<IReadOnlyList<RunningEditor>>.Success(editors));
    }
}
