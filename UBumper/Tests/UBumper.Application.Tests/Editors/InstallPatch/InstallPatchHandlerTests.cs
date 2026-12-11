using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using UBumper.Abstractions.Editors.InstallPatch;
using UBumper.Application.Editors.InstallPatch;
using UBumper.Application.Tests.TestSupport;
using UBumper.Domain.Editors;
using UBumper.Domain.Results;
using UBumper.Domain.Versions;
using static UBumper.Application.Tests.TestSupport.TestData;

namespace UBumper.Application.Tests.Editors.InstallPatch;

public sealed class InstallPatchHandlerTests
{
    private readonly Mock<IEditorCatalog> _catalog = new();
    private readonly Mock<IEditorInstaller> _installer = new();
    private readonly List<IReadOnlyList<InstalledEditor>> _installedLists = [];

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task HandleAsync_ReturnsAlreadyInstalledWithoutInstalling_WhenTheTargetIsInstalled()
    {
        // Arrange
        GivenInstalled("6000.3.27f2", "6000.3.30f1");
        InstallPatchHandler handler = CreateHandler();

        // Act
        OperationResult<InstallPatchResponse> result = await handler.HandleAsync(Request("6000.3.30f1"), Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(InstallPatchOutcome.AlreadyInstalled, result.Value.Outcome);
        _installer.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_UpgradesFromTheNewestInstalledPatchInTheLine_WhenNoInstalledVersionIsGiven()
    {
        // Arrange
        GivenInstalled("6000.3.12f1", "6000.3.27f2", "6000.0.62f1", "6000.7.0f1");
        GivenInstalledAfter("6000.3.27f2", "6000.3.30f1");
        GivenUpgradeSucceeds();
        InstallPatchHandler handler = CreateHandler();

        // Act
        OperationResult<InstallPatchResponse> result = await handler.HandleAsync(Request("6000.3.30f1"), Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(InstallPatchOutcome.Installed, result.Value.Outcome);
        Assert.Equal(V("6000.3.27f2"), result.Value.UpgradedFrom);
        _installer.Verify(installer => installer.InstallLatestPatchAsync(V("6000.3.27f2"), false, It.IsAny<IProgress<InstallProgress>>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_InstallsTheTargetOnItsOwn_WhenNoEditorOfTheLineIsInstalled()
    {
        // Arrange
        GivenInstalled("2022.3.62f2");
        GivenInstalledAfter("2022.3.62f2", "6000.3.30f1");
        _installer
            .Setup(installer => installer.InstallAsync(V("6000.3.30f1"), false, It.IsAny<IProgress<InstallProgress>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult.Success());
        InstallPatchHandler handler = CreateHandler();

        // Act
        OperationResult<InstallPatchResponse> result = await handler.HandleAsync(Request("6000.3.30f1"), Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Null(result.Value.UpgradedFrom);
        _installer.Verify(installer => installer.InstallLatestPatchAsync(It.IsAny<EditorVersion>(), It.IsAny<bool>(), It.IsAny<IProgress<InstallProgress>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_PassesLicenceAcceptanceAndProgressThrough_WhenTheUserAccepted()
    {
        // Arrange
        GivenInstalled("6000.3.27f2");
        GivenInstalledAfter("6000.3.27f2", "6000.3.30f1");
        _installer
            .Setup(installer => installer.InstallLatestPatchAsync(It.IsAny<EditorVersion>(), It.IsAny<bool>(), It.IsAny<IProgress<InstallProgress>>(), It.IsAny<CancellationToken>()))
            .Callback((EditorVersion _, bool _, IProgress<InstallProgress>? progress, CancellationToken _) =>
                progress!.Report(new InstallProgress(InstallPhase.Downloading, 42, "Downloading")))
            .ReturnsAsync(OperationResult.Success());
        RecordingProgress<InstallProgress> progress = new();
        InstallPatchHandler handler = CreateHandler();

        // Act
        OperationResult<InstallPatchResponse> result = await handler.HandleAsync(
            new InstallPatchRequest(V("6000.3.30f1"), null, AcceptLicences: true, progress),
            Token);

        // Assert
        Assert.True(result.IsSuccess);
        _installer.Verify(installer => installer.InstallLatestPatchAsync(V("6000.3.27f2"), true, progress, It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal(InstallPhase.Starting, progress.Reports[0].Phase);
        Assert.Contains(new InstallProgress(InstallPhase.Downloading, 42, "Downloading"), progress.Reports);
    }

    [Theory]
    [InlineData(ErrorKind.CliNotFound)]
    [InlineData(ErrorKind.Failed)]
    [InlineData(ErrorKind.LicenceAcceptanceRequired)]
    [InlineData(ErrorKind.Busy)]
    public async Task HandleAsync_ReturnsTheInstallersFailure_WhenTheInstallFails(ErrorKind kind)
    {
        // Arrange
        GivenInstalled("6000.3.27f2");
        _installer
            .Setup(installer => installer.InstallLatestPatchAsync(It.IsAny<EditorVersion>(), It.IsAny<bool>(), It.IsAny<IProgress<InstallProgress>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult.Failure(kind, "nope"));
        InstallPatchHandler handler = CreateHandler();

        // Act
        OperationResult<InstallPatchResponse> result = await handler.HandleAsync(Request("6000.3.30f1"), Token);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(kind, result.Error.Kind);
    }

    [Fact]
    public async Task HandleAsync_ReturnsCliNotFound_WhenTheInstalledEditorsCannotBeListed()
    {
        // Arrange
        _catalog
            .Setup(catalog => catalog.GetInstalledEditorsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<IReadOnlyList<InstalledEditor>>.Failure(ErrorKind.CliNotFound, "no unity"));
        InstallPatchHandler handler = CreateHandler();

        // Act
        OperationResult<InstallPatchResponse> result = await handler.HandleAsync(Request("6000.3.30f1"), Token);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.CliNotFound, result.Error.Kind);
        _installer.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_ReturnsCancelled_WhenCancelledDuringTheInstall()
    {
        // Arrange
        GivenInstalled("6000.3.27f2");
        using CancellationTokenSource source = new();
        _installer
            .Setup(installer => installer.InstallLatestPatchAsync(It.IsAny<EditorVersion>(), It.IsAny<bool>(), It.IsAny<IProgress<InstallProgress>>(), It.IsAny<CancellationToken>()))
            .Returns(async (EditorVersion _, bool _, IProgress<InstallProgress>? _, CancellationToken token) =>
            {
                await source.CancelAsync();
                token.ThrowIfCancellationRequested();
                return OperationResult.Success();
            });
        InstallPatchHandler handler = CreateHandler();

        // Act
        OperationResult<InstallPatchResponse> result = await handler.HandleAsync(Request("6000.3.30f1"), source.Token);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.Cancelled, result.Error.Kind);
    }

    [Fact]
    public async Task HandleAsync_Fails_WhenANewerPatchWasInstalledInsteadOfTheTarget()
    {
        // Arrange
        GivenInstalled("6000.3.27f2");
        GivenInstalledAfter("6000.3.27f2", "6000.3.31f1");
        GivenUpgradeSucceeds();
        InstallPatchHandler handler = CreateHandler();

        // Act
        OperationResult<InstallPatchResponse> result = await handler.HandleAsync(Request("6000.3.30f1"), Token);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.Failed, result.Error.Kind);
        Assert.Contains("6000.3.31f1", result.Error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("6000.0.62f1")]
    [InlineData("6000.3.30f1")]
    [InlineData("6000.3.31f1")]
    public async Task HandleAsync_FailsValidation_WhenTheInstalledVersionIsNotAnOlderPatchOfTheLine(string installed)
    {
        // Arrange
        InstallPatchHandler handler = CreateHandler();

        // Act
        OperationResult<InstallPatchResponse> result = await handler.HandleAsync(
            new InstallPatchRequest(V("6000.3.30f1"), V(installed), false, null),
            Token);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.InvalidRequest, result.Error.Kind);
        _catalog.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_FailsValidation_WhenTheTargetIsMissing()
    {
        // Arrange
        InstallPatchHandler handler = CreateHandler();

        // Act
        OperationResult<InstallPatchResponse> result = await handler.HandleAsync(new InstallPatchRequest(null!, null, false, null), Token);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.InvalidRequest, result.Error.Kind);
    }

    private static InstallPatchRequest Request(string target)
    {
        return new InstallPatchRequest(V(target), null, false, null);
    }

    private static InstalledEditor Editor(string version)
    {
        return new InstalledEditor(V(version), "x86_64", "C:/Unity/" + version + "/Unity.exe", ["Windows"], false);
    }

    private InstallPatchHandler CreateHandler()
    {
        return new InstallPatchHandler(new InstallPatchValidator(), _catalog.Object, _installer.Object, NullLogger<InstallPatchHandler>.Instance);
    }

    private void GivenInstalled(params string[] versions)
    {
        _installedLists.Add(versions.Select(Editor).ToList());
        GivenCatalogSequence();
    }

    private void GivenInstalledAfter(params string[] versions)
    {
        _installedLists.Add(versions.Select(Editor).ToList());
        GivenCatalogSequence();
    }

    private void GivenCatalogSequence()
    {
        int call = 0;
        _catalog
            .Setup(catalog => catalog.GetInstalledEditorsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                IReadOnlyList<InstalledEditor> list = _installedLists[Math.Min(call, _installedLists.Count - 1)];
                call++;
                return OperationResult<IReadOnlyList<InstalledEditor>>.Success(list);
            });
    }

    private void GivenUpgradeSucceeds()
    {
        _installer
            .Setup(installer => installer.InstallLatestPatchAsync(It.IsAny<EditorVersion>(), It.IsAny<bool>(), It.IsAny<IProgress<InstallProgress>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult.Success());
    }
}
