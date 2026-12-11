using Moq;
using UBumper.Abstractions.Updates.CheckForUpdates;
using UBumper.Desktop.Services;
using UBumper.Desktop.Tests.TestSupport;
using UBumper.Desktop.ViewModels.UpdateFlow;
using static UBumper.Desktop.Tests.TestSupport.TestData;

namespace UBumper.Desktop.Tests.Services;

public sealed class UpdateWindowLauncherTests
{
    private readonly UpdateFlowMocks _mocks = new();
    private readonly Mock<IUpdateWindowFactory> _windows = new();
    private readonly List<FakeWindow> _created = [];

    public UpdateWindowLauncherTests()
    {
        _windows
            .Setup(factory => factory.Create(It.IsAny<UpdateViewModel>()))
            .Returns(() =>
            {
                FakeWindow window = new();
                _created.Add(window);
                return window;
            });
    }

    [Fact]
    public async Task LaunchAsync_ShowsOneWindowAndStartsTheFlow_WhenNoneIsOpen()
    {
        // Arrange
        UpdateWindowLauncher launcher = new(_mocks.Factory, _windows.Object);

        // Act
        await launcher.LaunchAsync(Update("6000.3.30f1", "Alpha"), TestContext.Current.CancellationToken);

        // Assert
        FakeWindow window = Assert.Single(_created);
        Assert.Equal(1, window.Shown);
        _mocks.Install.Verify(handler => handler.HandleAsync(It.IsAny<Abstractions.Editors.InstallPatch.InstallPatchRequest>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task LaunchAsync_BringsTheOpenWindowToTheFront_WhenAnotherLineIsAskedFor()
    {
        // Arrange
        UpdateWindowLauncher launcher = new(_mocks.Factory, _windows.Object);
        await launcher.LaunchAsync(Update("6000.3.30f1", "Alpha"), TestContext.Current.CancellationToken);

        // Act
        await launcher.LaunchAsync(Update("2022.3.62f3", "Beta"), TestContext.Current.CancellationToken);

        // Assert
        FakeWindow window = Assert.Single(_created);
        Assert.Equal(2, window.BroughtToFront);
    }

    [Fact]
    public async Task LaunchAsync_OpensANewWindowAndRefreshesTheTray_WhenTheFirstWasClosed()
    {
        // Arrange
        UpdateWindowLauncher launcher = new(_mocks.Factory, _windows.Object);
        PatchUpdate update = Update("6000.3.30f1", "Alpha");
        await launcher.LaunchAsync(update, TestContext.Current.CancellationToken);
        _created[0].Close();

        // Act
        await launcher.LaunchAsync(update, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(2, _created.Count);
        _mocks.Trigger.Verify(trigger => trigger.RequestCheck(), Times.Once);
    }

    private sealed class FakeWindow : IUpdateWindow
    {
        public event EventHandler? Closed;

        public int Shown { get; private set; }

        public int BroughtToFront { get; private set; }

        public void Show()
        {
            Shown++;
        }

        public void BringToFront()
        {
            BroughtToFront++;
        }

        public void Close()
        {
            Closed?.Invoke(this, EventArgs.Empty);
        }
    }
}
