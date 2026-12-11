using Moq;
using UBumper.Abstractions.Projects.FindOpenProjects;
using UBumper.Application.Projects.FindOpenProjects;
using UBumper.Domain.Editors;
using UBumper.Domain.Projects;
using UBumper.Domain.Results;
using static UBumper.Application.Tests.TestSupport.TestData;

namespace UBumper.Application.Tests.Projects.FindOpenProjects;

public sealed class FindOpenProjectsHandlerTests
{
    private readonly Mock<IProjectRegistry> _registry = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task HandleAsync_ReturnsTheRequestedPathsThatAreOpen_WhenARunningEditorHasThem()
    {
        // Arrange
        _registry
            .Setup(registry => registry.GetRunningEditorsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<IReadOnlyList<RunningEditor>>.Success(
                [new RunningEditor(1, "C:/Projects/Beta/", V("6000.3.27f2")), new RunningEditor(2, null, null)]));
        FindOpenProjectsHandler handler = new(new FindOpenProjectsValidator(), _registry.Object);

        // Act
        OperationResult<FindOpenProjectsResponse> result = await handler.HandleAsync(
            new FindOpenProjectsRequest(["C:/Projects/Alpha", "C:/Projects/Beta"]),
            Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(["C:/Projects/Beta"], result.Value.OpenProjectPaths);
    }

    [Fact]
    public async Task HandleAsync_ReturnsTheFailure_WhenTheRunningEditorsCannotBeListed()
    {
        // Arrange
        _registry
            .Setup(registry => registry.GetRunningEditorsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<IReadOnlyList<RunningEditor>>.Failure(ErrorKind.CliNotFound, "no unity"));
        FindOpenProjectsHandler handler = new(new FindOpenProjectsValidator(), _registry.Object);

        // Act
        OperationResult<FindOpenProjectsResponse> result = await handler.HandleAsync(new FindOpenProjectsRequest(["C:/Projects/Alpha"]), Token);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.CliNotFound, result.Error.Kind);
    }

    [Fact]
    public async Task HandleAsync_FailsValidation_WhenThePathsAreMissing()
    {
        // Arrange
        FindOpenProjectsHandler handler = new(new FindOpenProjectsValidator(), _registry.Object);

        // Act
        OperationResult<FindOpenProjectsResponse> result = await handler.HandleAsync(new FindOpenProjectsRequest(null!), Token);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.InvalidRequest, result.Error.Kind);
        _registry.VerifyNoOtherCalls();
    }
}
