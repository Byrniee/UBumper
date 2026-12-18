using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using UBumper.Abstractions.Handlers;
using UBumper.Abstractions.Platform;
using UBumper.Abstractions.Startup.SyncStartAtLogin;
using UBumper.Domain.Results;
using UBumper.Scheduling.Startup;

namespace UBumper.Scheduling.Tests.Startup;

public sealed class StartAtLoginSyncHostedServiceTests
{
    private readonly Mock<IRequestHandler<SyncStartAtLoginRequest, SyncStartAtLoginResponse>> _sync = new();
    private readonly Mock<IDataFolder> _dataFolder = new();

    public StartAtLoginSyncHostedServiceTests()
    {
        _sync
            .Setup(handler => handler.HandleAsync(It.IsAny<SyncStartAtLoginRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<SyncStartAtLoginResponse>.Success(new SyncStartAtLoginResponse(false, true)));
        _dataFolder.Setup(folder => folder.Path).Returns("/tmp/ubumper-test");
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task StartAsync_SyncsTheEntry_WhenTheDataFolderIsNotOverridden()
    {
        // Arrange
        _dataFolder.Setup(folder => folder.IsOverridden).Returns(false);

        // Act
        await CreateService().StartAsync(Token);

        // Assert
        _sync.Verify(handler => handler.HandleAsync(It.IsAny<SyncStartAtLoginRequest>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task StartAsync_SkipsTheSync_WhenTheDataFolderIsOverridden()
    {
        // Arrange
        _dataFolder.Setup(folder => folder.IsOverridden).Returns(true);

        // Act
        await CreateService().StartAsync(Token);

        // Assert
        _sync.Verify(handler => handler.HandleAsync(It.IsAny<SyncStartAtLoginRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private StartAtLoginSyncHostedService CreateService()
    {
        return new StartAtLoginSyncHostedService(_sync.Object, _dataFolder.Object, NullLogger<StartAtLoginSyncHostedService>.Instance);
    }
}
