using Moq;
using UBumper.Desktop.Services;
using UBumper.Desktop.Tests.TestSupport;
using UBumper.Desktop.ViewModels.Main;
using static UBumper.Desktop.Tests.TestSupport.TestData;

namespace UBumper.Desktop.Tests.Services;

public sealed class MainWindowLauncherTests
{
    private static readonly DateTimeOffset CheckedAt = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);

    private readonly UpdateFlowMocks _flow = new();
    private readonly DesktopMocks _desktop = new();
    private readonly Mock<IMainViewModelFactory> _viewModels = new();
    private readonly Mock<IMainWindowFactory> _windows = new();
    private readonly List<(Mock<IMainWindow> Window, MainViewModel ViewModel)> _created = [];

    public MainWindowLauncherTests()
    {
        _viewModels
            .Setup(factory => factory.Create())
            .Returns(() => new MainViewModel(_flow.Factory, _desktop.Factory.CreateMinor, release => new AppReleaseViewModel(release, _desktop.UrlLauncher.Object), _desktop.Trigger.Object, _desktop.Settings.Object));
        _windows
            .Setup(factory => factory.Create(It.IsAny<MainViewModel>()))
            .Returns((MainViewModel viewModel) =>
            {
                Mock<IMainWindow> window = new();
                _created.Add((window, viewModel));
                return window.Object;
            });
    }

    [Fact]
    public void Show_OpensOneWindowWithTheLatestUpdates_WhenCalledTwice()
    {
        // Arrange
        MainWindowLauncher launcher = new(_viewModels.Object, _windows.Object);
        launcher.Refresh(new UpdatesSnapshot([Update("6000.3.30f1", "Alpha")], [], "1 update", false, CheckedAt));

        // Act
        launcher.Show();
        launcher.Show();

        // Assert
        (Mock<IMainWindow> window, MainViewModel viewModel) = Assert.Single(_created);
        window.Verify(created => created.Show(), Times.Once);
        window.Verify(created => created.BringToFront(), Times.Exactly(2));
        Assert.Single(viewModel.Lines);
    }

    [Fact]
    public void Refresh_UpdatesTheOpenWindow_WhenACheckFinishes()
    {
        // Arrange
        MainWindowLauncher launcher = new(_viewModels.Object, _windows.Object);
        launcher.Show();

        // Act
        launcher.Refresh(new UpdatesSnapshot([Update("6000.3.30f1", "Alpha")], [], "1 update", false, CheckedAt));

        // Assert
        Assert.Single(_created[0].ViewModel.Lines);
    }

    [Fact]
    public void Show_OpensANewWindow_WhenTheLastOneWasClosed()
    {
        // Arrange
        MainWindowLauncher launcher = new(_viewModels.Object, _windows.Object);
        launcher.Show();

        // Act
        _created[0].Window.Raise(window => window.Closed += null, EventArgs.Empty);
        launcher.Show();

        // Assert
        Assert.Equal(2, _created.Count);
    }

    [Fact]
    public void Show_OpensTheRequestedLine_WhenTheWindowIsAlreadyOpen()
    {
        // Arrange
        MainWindowLauncher launcher = new(_viewModels.Object, _windows.Object);
        launcher.Refresh(new UpdatesSnapshot([Update("6000.3.30f1", "Alpha"), Update("2022.3.62f3", "Beta")], [], "2 updates", false, CheckedAt));
        launcher.Show();

        // Act
        launcher.Show(V("2022.3.62f3"));

        // Assert
        MainViewModel viewModel = _created[0].ViewModel;
        Assert.Same(viewModel.Lines[1], viewModel.SelectedLine);
    }
}
