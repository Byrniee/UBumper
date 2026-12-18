using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using UBumper.Abstractions.Editors.RemoveUnusedEditor;
using UBumper.Application.Editors.RemoveUnusedEditor;
using UBumper.Domain.Editors;
using UBumper.Domain.Preferences;
using UBumper.Domain.Projects;
using UBumper.Domain.Results;
using UBumper.Domain.Versions;
using static UBumper.Application.Tests.TestSupport.TestData;

namespace UBumper.Application.Tests.Editors.RemoveUnusedEditor;

public sealed class RemoveUnusedEditorHandlerTests
{
    private static readonly EditorVersion Old = V("6000.3.27f2");
    private static readonly EditorVersion Target = V("6000.3.30f1");

    private readonly Mock<IPreferencesStore> _preferences = new();
    private readonly Mock<IEditorCatalog> _catalog = new();
    private readonly Mock<IProjectRegistry> _registry = new();
    private readonly Mock<IProjectVersionFile> _versionFile = new();
    private readonly Mock<IEditorInstaller> _installer = new();

    public RemoveUnusedEditorHandlerTests()
    {
        GivenPreferences(UserPreferences.Default);
        GivenInstalled(Editor("6000.3.27f2"), Editor("6000.3.30f1"));
        GivenRunning();
        GivenProjects();
        _installer
            .Setup(installer => installer.UninstallAsync(It.IsAny<EditorVersion>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult.Success());
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task HandleAsync_UninstallsTheEditor_WhenNothingNeedsIt()
    {
        // Arrange
        GivenProjects(Project("Moved", "6000.3.27f2"));
        GivenActualVersion("C:/Projects/Moved", "6000.3.30f1");
        RemoveUnusedEditorHandler handler = CreateHandler();

        // Act
        OperationResult<RemoveUnusedEditorResponse> result = await handler.HandleAsync(Request(), Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.True(result.Value.Removed);
        Assert.Null(result.Value.KeptReason);
        _installer.Verify(installer => installer.UninstallAsync(Old, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_KeepsTheEditor_WhenTheSettingIsOff()
    {
        // Arrange
        GivenPreferences(UserPreferences.Default with { RemoveOldEditors = false });
        RemoveUnusedEditorHandler handler = CreateHandler();

        // Act
        OperationResult<RemoveUnusedEditorResponse> result = await handler.HandleAsync(Request(), Token);

        // Assert
        AssertKept(result, EditorKeptReason.SettingOff);
    }

    [Fact]
    public async Task HandleAsync_KeepsTheEditor_WhenItIsTheTarget()
    {
        // Arrange
        RemoveUnusedEditorHandler handler = CreateHandler();

        // Act
        OperationResult<RemoveUnusedEditorResponse> result = await handler.HandleAsync(new RemoveUnusedEditorRequest(Target, Target), Token);

        // Assert
        AssertKept(result, EditorKeptReason.IsTarget);
    }

    [Fact]
    public async Task HandleAsync_KeepsTheEditor_WhenItIsNotInstalled()
    {
        // Arrange
        GivenInstalled(Editor("6000.3.30f1"));
        RemoveUnusedEditorHandler handler = CreateHandler();

        // Act
        OperationResult<RemoveUnusedEditorResponse> result = await handler.HandleAsync(Request(), Token);

        // Assert
        AssertKept(result, EditorKeptReason.NotInstalled);
    }

    [Fact]
    public async Task HandleAsync_KeepsTheEditor_WhenItIsTheDefaultEditor()
    {
        // Arrange
        GivenInstalled(Editor("6000.3.27f2") with { IsDefault = true }, Editor("6000.3.30f1"));
        RemoveUnusedEditorHandler handler = CreateHandler();

        // Act
        OperationResult<RemoveUnusedEditorResponse> result = await handler.HandleAsync(Request(), Token);

        // Assert
        AssertKept(result, EditorKeptReason.IsDefaultEditor);
    }

    [Fact]
    public async Task HandleAsync_KeepsTheEditor_WhenARunningEditorUsesIt()
    {
        // Arrange
        GivenRunning(new RunningEditor(12345, "C:/Elsewhere/Open", Old));
        RemoveUnusedEditorHandler handler = CreateHandler();

        // Act
        OperationResult<RemoveUnusedEditorResponse> result = await handler.HandleAsync(Request(), Token);

        // Assert
        AssertKept(result, EditorKeptReason.InUseByRunningEditor);
    }

    [Fact]
    public async Task HandleAsync_KeepsTheEditor_WhenARunningEditorsVersionIsUnknown()
    {
        // Arrange
        GivenRunning(new RunningEditor(12345, null, null));
        RemoveUnusedEditorHandler handler = CreateHandler();

        // Act
        OperationResult<RemoveUnusedEditorResponse> result = await handler.HandleAsync(Request(), Token);

        // Assert
        AssertKept(result, EditorKeptReason.CouldNotCheck);
    }

    [Fact]
    public async Task HandleAsync_KeepsTheEditorAndNamesTheProjects_WhenAProjectFileStillRecordsIt()
    {
        // Arrange
        GivenProjects(Project("Stale", "6000.3.30f1"), Project("Behind", "6000.3.27f2"));
        GivenActualVersion("C:/Projects/Stale", "6000.3.27f2");
        GivenActualVersion("C:/Projects/Behind", "6000.3.27f2");
        RemoveUnusedEditorHandler handler = CreateHandler();

        // Act
        OperationResult<RemoveUnusedEditorResponse> result = await handler.HandleAsync(Request(), Token);

        // Assert
        AssertKept(result, EditorKeptReason.UsedByProjects);
        Assert.Equal(["Stale", "Behind"], result.Value!.UsedBy);
    }

    [Fact]
    public async Task HandleAsync_TrustsTheProjectFileOverTheStaleRegistry_WhenAQuickMoveChangedIt()
    {
        // Arrange
        GivenProjects(Project("QuickMoved", "6000.3.27f2"));
        GivenActualVersion("C:/Projects/QuickMoved", "6000.3.30f1");
        RemoveUnusedEditorHandler handler = CreateHandler();

        // Act
        OperationResult<RemoveUnusedEditorResponse> result = await handler.HandleAsync(Request(), Token);

        // Assert
        Assert.True(result.Value!.Removed);
    }

    [Fact]
    public async Task HandleAsync_FallsBackToTheRegistryVersion_WhenAProjectFileCannotBeRead()
    {
        // Arrange
        GivenProjects(Project("Gone", "6000.3.27f2"));
        _versionFile
            .Setup(file => file.ReadAsync("C:/Projects/Gone", It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<ProjectVersion>.Failure(ErrorKind.NotFound, "missing"));
        RemoveUnusedEditorHandler handler = CreateHandler();

        // Act
        OperationResult<RemoveUnusedEditorResponse> result = await handler.HandleAsync(Request(), Token);

        // Assert
        AssertKept(result, EditorKeptReason.UsedByProjects);
    }

    [Fact]
    public async Task HandleAsync_KeepsTheEditor_WhenTheProjectsCannotBeListed()
    {
        // Arrange
        _registry
            .Setup(registry => registry.GetProjectsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<IReadOnlyList<UnityProject>>.Failure(ErrorKind.Failed, "registry locked"));
        RemoveUnusedEditorHandler handler = CreateHandler();

        // Act
        OperationResult<RemoveUnusedEditorResponse> result = await handler.HandleAsync(Request(), Token);

        // Assert
        AssertKept(result, EditorKeptReason.CouldNotCheck);
        Assert.Contains("registry locked", result.Value!.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HandleAsync_KeepsTheEditor_WhenTheRunningEditorsCannotBeListed()
    {
        // Arrange
        _registry
            .Setup(registry => registry.GetRunningEditorsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<IReadOnlyList<RunningEditor>>.Failure(ErrorKind.Failed, "ps failed"));
        RemoveUnusedEditorHandler handler = CreateHandler();

        // Act
        OperationResult<RemoveUnusedEditorResponse> result = await handler.HandleAsync(Request(), Token);

        // Assert
        AssertKept(result, EditorKeptReason.CouldNotCheck);
    }

    [Fact]
    public async Task HandleAsync_KeepsTheEditor_WhenTheInstalledEditorsCannotBeListed()
    {
        // Arrange
        _catalog
            .Setup(catalog => catalog.GetInstalledEditorsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<IReadOnlyList<InstalledEditor>>.Failure(ErrorKind.CliNotFound, "no unity"));
        RemoveUnusedEditorHandler handler = CreateHandler();

        // Act
        OperationResult<RemoveUnusedEditorResponse> result = await handler.HandleAsync(Request(), Token);

        // Assert
        AssertKept(result, EditorKeptReason.CouldNotCheck);
    }

    [Fact]
    public async Task HandleAsync_KeepsTheEditor_WhenTheSettingsCannotBeRead()
    {
        // Arrange
        _preferences
            .Setup(store => store.LoadAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<UserPreferences>.Failure(ErrorKind.Failed, "disk"));
        RemoveUnusedEditorHandler handler = CreateHandler();

        // Act
        OperationResult<RemoveUnusedEditorResponse> result = await handler.HandleAsync(Request(), Token);

        // Assert
        AssertKept(result, EditorKeptReason.CouldNotCheck);
    }

    [Fact]
    public async Task HandleAsync_ReportsUninstallFailed_WhenTheUninstallFails()
    {
        // Arrange
        _installer
            .Setup(installer => installer.UninstallAsync(Old, It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult.Failure(ErrorKind.Failed, "access denied"));
        RemoveUnusedEditorHandler handler = CreateHandler();

        // Act
        OperationResult<RemoveUnusedEditorResponse> result = await handler.HandleAsync(Request(), Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.False(result.Value.Removed);
        Assert.Equal(EditorKeptReason.UninstallFailed, result.Value.KeptReason);
        Assert.Equal("access denied", result.Value.Detail);
    }

    [Fact]
    public async Task HandleAsync_FailsValidation_WhenTheVersionIsMissing()
    {
        // Arrange
        RemoveUnusedEditorHandler handler = CreateHandler();

        // Act
        OperationResult<RemoveUnusedEditorResponse> result = await handler.HandleAsync(new RemoveUnusedEditorRequest(null!, Target), Token);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.InvalidRequest, result.Error.Kind);
        _installer.VerifyNoOtherCalls();
    }

    private static RemoveUnusedEditorRequest Request()
    {
        return new RemoveUnusedEditorRequest(Old, Target);
    }

    private static InstalledEditor Editor(string version)
    {
        return new InstalledEditor(V(version), "x86_64", "C:/Unity/" + version + "/Unity.exe", [], false);
    }

    private void AssertKept(OperationResult<RemoveUnusedEditorResponse> result, EditorKeptReason reason)
    {
        Assert.True(result.IsSuccess);
        Assert.False(result.Value.Removed);
        Assert.Equal(reason, result.Value.KeptReason);
        _installer.Verify(installer => installer.UninstallAsync(It.IsAny<EditorVersion>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private RemoveUnusedEditorHandler CreateHandler()
    {
        return new RemoveUnusedEditorHandler(
            new RemoveUnusedEditorValidator(),
            _preferences.Object,
            _catalog.Object,
            _registry.Object,
            _versionFile.Object,
            _installer.Object,
            NullLogger<RemoveUnusedEditorHandler>.Instance);
    }

    private void GivenPreferences(UserPreferences preferences)
    {
        _preferences
            .Setup(store => store.LoadAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<UserPreferences>.Success(preferences));
    }

    private void GivenInstalled(params InstalledEditor[] editors)
    {
        _catalog
            .Setup(catalog => catalog.GetInstalledEditorsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<IReadOnlyList<InstalledEditor>>.Success(editors));
    }

    private void GivenRunning(params RunningEditor[] editors)
    {
        _registry
            .Setup(registry => registry.GetRunningEditorsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<IReadOnlyList<RunningEditor>>.Success(editors));
    }

    private void GivenProjects(params UnityProject[] projects)
    {
        _registry
            .Setup(registry => registry.GetProjectsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<IReadOnlyList<UnityProject>>.Success(projects));
        foreach (UnityProject project in projects)
        {
            GivenActualVersion(project.Path, project.Version.ToString());
        }
    }

    private void GivenActualVersion(string path, string version)
    {
        _versionFile
            .Setup(file => file.ReadAsync(path, It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<ProjectVersion>.Success(new ProjectVersion(V(version), null)));
    }
}
