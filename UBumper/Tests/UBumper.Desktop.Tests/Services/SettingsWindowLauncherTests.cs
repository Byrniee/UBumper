using Moq;
using UBumper.Abstractions.Preferences.GetPreferences;
using UBumper.Desktop.Services;
using UBumper.Desktop.Tests.TestSupport;
using UBumper.Desktop.ViewModels.Settings;

namespace UBumper.Desktop.Tests.Services;

public sealed class SettingsWindowLauncherTests
{
    private readonly SettingsMocks _mocks = new();
    private readonly Mock<ISettingsViewModelFactory> _viewModels = new();
    private readonly Mock<ISettingsWindowFactory> _windows = new();
    private readonly List<FakeSettingsWindow> _created = [];

    public SettingsWindowLauncherTests()
    {
        _viewModels.Setup(factory => factory.Create()).Returns(() => _mocks.Factory.Create());
        _windows
            .Setup(factory => factory.Create(It.IsAny<SettingsViewModel>()))
            .Returns(() =>
            {
                FakeSettingsWindow window = new();
                _created.Add(window);
                return window;
            });
    }

    [Fact]
    public void Launch_ShowsOneWindowAndLoadsTheSettings_WhenNoneIsOpen()
    {
        // Arrange
        SettingsWindowLauncher launcher = new(_viewModels.Object, _windows.Object);

        // Act
        launcher.Launch();

        // Assert
        FakeSettingsWindow window = Assert.Single(_created);
        Assert.Equal(1, window.Shown);
        _mocks.GetPreferences.Verify(handler => handler.HandleAsync(It.IsAny<GetPreferencesRequest>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public void Launch_BringsTheOpenWindowToTheFront_WhenAskedAgain()
    {
        // Arrange
        SettingsWindowLauncher launcher = new(_viewModels.Object, _windows.Object);
        launcher.Launch();

        // Act
        launcher.Launch();

        // Assert
        FakeSettingsWindow window = Assert.Single(_created);
        Assert.Equal(2, window.BroughtToFront);
    }

    [Fact]
    public void Launch_OpensANewWindow_WhenTheFirstWasClosed()
    {
        // Arrange
        SettingsWindowLauncher launcher = new(_viewModels.Object, _windows.Object);
        launcher.Launch();
        _created[0].Close();

        // Act
        launcher.Launch();

        // Assert
        Assert.Equal(2, _created.Count);
        Assert.Equal(1, _created[1].Shown);
    }

    private sealed class FakeSettingsWindow : ISettingsWindow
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
