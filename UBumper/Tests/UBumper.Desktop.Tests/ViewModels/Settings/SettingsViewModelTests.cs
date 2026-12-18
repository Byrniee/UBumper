using Moq;
using UBumper.Abstractions.Cli.CheckCliAvailable;
using UBumper.Abstractions.Preferences.GetPreferences;
using UBumper.Abstractions.Preferences.UpdatePreferences;
using UBumper.Abstractions.Projects.SetProjectPinned;
using UBumper.Abstractions.Updates.ListHiddenUpdates;
using UBumper.Abstractions.Updates.UnskipVersion;
using UBumper.Abstractions.Updates.UnsnoozeUpdate;
using UBumper.Desktop.Tests.TestSupport;
using UBumper.Desktop.ViewModels.Settings;
using UBumper.Domain.Preferences;
using UBumper.Domain.Results;
using UBumper.Domain.Versions;

namespace UBumper.Desktop.Tests.ViewModels.Settings;

public sealed class SettingsViewModelTests
{
    private static readonly DateTimeOffset SnoozeEnd = new(2026, 12, 12, 9, 0, 0, TimeSpan.Zero);

    private readonly SettingsMocks _mocks = new();

    [Fact]
    public async Task LoadAsync_FillsTheFormFromTheSavedSettings_WhenTheyLoad()
    {
        // Arrange
        _mocks.Stored = new UserPreferences(TimeSpan.FromDays(1), false, UpgradeMode.Full, true, false);

        // Act
        SettingsViewModel settings = await _mocks.CreateLoadedAsync();

        // Assert
        Assert.True(settings.IsLoaded);
        Assert.False(settings.IsDirty);
        Assert.Equal(TimeSpan.FromDays(1), settings.SelectedPollInterval?.Interval);
        Assert.Equal("Every day", settings.SelectedPollInterval?.Label);
        Assert.False(settings.RemoveOldEditors);
        Assert.Equal(1, settings.UpgradeModeIndex);
        Assert.True(settings.StartAtLogin);
        Assert.False(settings.NotifyAboutMinorReleases);
        Assert.Null(settings.ErrorMessage);
    }

    [Fact]
    public void PollIntervals_OfferThePresets_WhenCreated()
    {
        // Act
        SettingsViewModel settings = _mocks.Factory.Create();

        // Assert
        Assert.Equal(
            ["Every hour", "Every 3 hours", "Every 6 hours", "Every 12 hours", "Every day", "Every 7 days"],
            settings.PollIntervals.Select(option => option.Label));
        Assert.False(settings.IsLoaded);
        Assert.False(settings.SaveCommand.CanExecute(null));
    }

    [Fact]
    public async Task LoadAsync_KeepsAnIntervalThatIsNotAPreset_WhenOneWasSaved()
    {
        // Arrange
        _mocks.Stored = UserPreferences.Default with { PollInterval = TimeSpan.FromHours(2) };

        // Act
        SettingsViewModel settings = await _mocks.CreateLoadedAsync();

        // Assert
        Assert.Equal("Every 2 hours", settings.SelectedPollInterval?.Label);
        Assert.Equal(TimeSpan.FromHours(2), settings.PollIntervals[1].Interval);
        Assert.Equal(7, settings.PollIntervals.Count);
        Assert.False(settings.IsDirty);
    }

    [Fact]
    public async Task LoadAsync_ShowsTheErrorAndDisablesSave_WhenTheSettingsCannotBeLoaded()
    {
        // Arrange
        _mocks.GetPreferences
            .Setup(handler => handler.HandleAsync(It.IsAny<GetPreferencesRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<GetPreferencesResponse>.Failure(ErrorKind.Failed, "disk"));

        // Act
        SettingsViewModel settings = await _mocks.CreateLoadedAsync();

        // Assert
        Assert.Equal("Could not load the settings: disk", settings.ErrorMessage);
        Assert.False(settings.IsLoaded);
        Assert.False(settings.SaveCommand.CanExecute(null));
    }

    [Fact]
    public async Task IsDirty_FollowsTheForm_WhenAValueChangesAndChangesBack()
    {
        // Arrange
        SettingsViewModel settings = await _mocks.CreateLoadedAsync();

        // Act
        settings.StartAtLogin = true;
        bool dirtyAfterChange = settings.IsDirty;
        settings.StartAtLogin = false;

        // Assert
        Assert.True(dirtyAfterChange);
        Assert.False(settings.IsDirty);
    }

    [Fact]
    public async Task IsDirty_IsSet_WhenAnotherPollIntervalIsChosen()
    {
        // Arrange
        SettingsViewModel settings = await _mocks.CreateLoadedAsync();

        // Act
        settings.SelectedPollInterval = settings.PollIntervals[0];

        // Assert
        Assert.True(settings.IsDirty);
    }

    [Fact]
    public async Task SaveAsync_SavesTheFormAndCloses_WhenSomethingChanged()
    {
        // Arrange
        SettingsViewModel settings = await _mocks.CreateLoadedAsync();
        int closed = 0;
        settings.CloseRequested += (_, _) => closed++;
        settings.SelectedPollInterval = settings.PollIntervals.Single(option => option.Interval == TimeSpan.FromHours(12));
        settings.RemoveOldEditors = false;
        settings.UpgradeModeIndex = 1;
        settings.StartAtLogin = true;
        settings.NotifyAboutMinorReleases = false;

        // Act
        await settings.SaveCommand.ExecuteAsync(null);

        // Assert
        _mocks.UpdatePreferences.Verify(
            handler => handler.HandleAsync(new UpdatePreferencesRequest(TimeSpan.FromHours(12), false, UpgradeMode.Full, true, false), It.IsAny<CancellationToken>()),
            Times.Once);
        Assert.Equal(1, closed);
        Assert.False(settings.IsDirty);
    }

    [Fact]
    public async Task SaveAsync_ClosesWithoutSaving_WhenNothingChanged()
    {
        // Arrange
        SettingsViewModel settings = await _mocks.CreateLoadedAsync();
        int closed = 0;
        settings.CloseRequested += (_, _) => closed++;

        // Act
        await settings.SaveCommand.ExecuteAsync(null);

        // Assert
        Assert.Equal(1, closed);
        _mocks.UpdatePreferences.Verify(handler => handler.HandleAsync(It.IsAny<UpdatePreferencesRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task SaveAsync_ShowsTheErrorAndStaysOpen_WhenSavingFails()
    {
        // Arrange
        _mocks.UpdatePreferences
            .Setup(handler => handler.HandleAsync(It.IsAny<UpdatePreferencesRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<UpdatePreferencesResponse>.Failure(ErrorKind.Failed, "Could not turn on start at login: Access is denied."));
        SettingsViewModel settings = await _mocks.CreateLoadedAsync();
        int closed = 0;
        settings.CloseRequested += (_, _) => closed++;
        settings.StartAtLogin = true;

        // Act
        await settings.SaveCommand.ExecuteAsync(null);

        // Assert
        Assert.Equal("Could not turn on start at login: Access is denied.", settings.ErrorMessage);
        Assert.Equal(0, closed);
        Assert.True(settings.IsDirty);
        Assert.True(settings.StartAtLogin);
        Assert.False(settings.IsSaving);
    }

    [Fact]
    public async Task Cancel_ClosesWithoutSaving_WhenTheFormWasChanged()
    {
        // Arrange
        SettingsViewModel settings = await _mocks.CreateLoadedAsync();
        int closed = 0;
        settings.CloseRequested += (_, _) => closed++;
        settings.StartAtLogin = true;

        // Act
        settings.CancelCommand.Execute(null);

        // Assert
        Assert.Equal(1, closed);
        _mocks.UpdatePreferences.Verify(handler => handler.HandleAsync(It.IsAny<UpdatePreferencesRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task LoadAsync_ListsSnoozesThenSkips_WhenSomeAreHidden()
    {
        // Arrange
        _mocks.Snoozes.Add(new SnoozedUpdate(EditorVersion.Parse("6000.3.29f1"), SnoozeEnd));
        _mocks.Skipped.Add(EditorVersion.Parse("6000.3.30f1"));

        // Act
        SettingsViewModel settings = await _mocks.CreateLoadedAsync();

        // Assert
        Assert.Equal(["6000.3.29f1", "6000.3.30f1"], settings.HiddenUpdates.Select(entry => entry.VersionText));
        Assert.Equal(["Snoozed until Sat 12 Dec 09:00", "Skipped"], settings.HiddenUpdates.Select(entry => entry.Description));
        Assert.False(settings.HasNoHiddenUpdates);
    }

    [Fact]
    public async Task LoadAsync_SaysWhichProjectItWaitsFor_WhenSnoozedUntilOneIsOpened()
    {
        // Arrange
        _mocks.Snoozes.Add(new SnoozedUpdate(EditorVersion.Parse("6000.3.29f1"), null));

        // Act
        SettingsViewModel settings = await _mocks.CreateLoadedAsync();

        // Assert
        Assert.Equal(["Until a 6000.3 project is opened"], settings.HiddenUpdates.Select(entry => entry.Description));
    }

    [Fact]
    public async Task LoadAsync_SaysNothingIsHidden_WhenNothingIsSkippedOrSnoozed()
    {
        // Act
        SettingsViewModel settings = await _mocks.CreateLoadedAsync();

        // Assert
        Assert.Empty(settings.HiddenUpdates);
        Assert.True(settings.HasNoHiddenUpdates);
    }

    [Fact]
    public async Task RestoreAsync_UnskipsAndRemovesTheEntry_WhenASkippedVersionIsRestored()
    {
        // Arrange
        _mocks.Skipped.Add(EditorVersion.Parse("6000.3.30f1"));
        SettingsViewModel settings = await _mocks.CreateLoadedAsync();

        // Act
        await settings.RestoreCommand.ExecuteAsync(settings.HiddenUpdates[0]);

        // Assert
        _mocks.Unskip.Verify(handler => handler.HandleAsync(new UnskipVersionRequest(EditorVersion.Parse("6000.3.30f1")), It.IsAny<CancellationToken>()), Times.Once);
        _mocks.Unsnooze.Verify(handler => handler.HandleAsync(It.IsAny<UnsnoozeUpdateRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        Assert.Empty(settings.HiddenUpdates);
        Assert.True(settings.HasNoHiddenUpdates);
    }

    [Fact]
    public async Task RestoreAsync_UnsnoozesAndRemovesTheEntry_WhenASnoozedVersionIsRestored()
    {
        // Arrange
        _mocks.Snoozes.Add(new SnoozedUpdate(EditorVersion.Parse("6000.3.29f1"), SnoozeEnd));
        SettingsViewModel settings = await _mocks.CreateLoadedAsync();

        // Act
        await settings.RestoreCommand.ExecuteAsync(settings.HiddenUpdates[0]);

        // Assert
        _mocks.Unsnooze.Verify(handler => handler.HandleAsync(new UnsnoozeUpdateRequest(EditorVersion.Parse("6000.3.29f1")), It.IsAny<CancellationToken>()), Times.Once);
        Assert.Empty(settings.HiddenUpdates);
    }

    [Fact]
    public async Task RestoreAsync_KeepsTheEntryAndShowsTheError_WhenRestoringFails()
    {
        // Arrange
        _mocks.Skipped.Add(EditorVersion.Parse("6000.3.30f1"));
        _mocks.Unskip
            .Setup(handler => handler.HandleAsync(It.IsAny<UnskipVersionRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<UnskipVersionResponse>.Failure(ErrorKind.Failed, "read-only"));
        SettingsViewModel settings = await _mocks.CreateLoadedAsync();

        // Act
        await settings.RestoreCommand.ExecuteAsync(settings.HiddenUpdates[0]);

        // Assert
        Assert.Single(settings.HiddenUpdates);
        Assert.Equal("Could not restore 6000.3.30f1: read-only", settings.HiddenUpdatesError);
    }

    [Fact]
    public async Task RestoreAsync_RemovesTheEntry_WhenItWasAlreadyGone()
    {
        // Arrange
        _mocks.Snoozes.Add(new SnoozedUpdate(EditorVersion.Parse("6000.3.29f1"), SnoozeEnd));
        _mocks.Unsnooze
            .Setup(handler => handler.HandleAsync(It.IsAny<UnsnoozeUpdateRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<UnsnoozeUpdateResponse>.Failure(ErrorKind.NotFound, "6000.3.29f1 is not snoozed."));
        SettingsViewModel settings = await _mocks.CreateLoadedAsync();

        // Act
        await settings.RestoreCommand.ExecuteAsync(settings.HiddenUpdates[0]);

        // Assert
        Assert.Empty(settings.HiddenUpdates);
        Assert.Null(settings.HiddenUpdatesError);
    }

    [Fact]
    public async Task LoadAsync_AllowsChangingStartAtLogin_WhenTheDataFolderIsNotOverridden()
    {
        // Act
        SettingsViewModel settings = await _mocks.CreateLoadedAsync();

        // Assert
        Assert.False(settings.IsDataFolderOverridden);
        Assert.True(settings.CanChangeStartAtLogin);
    }

    [Fact]
    public async Task LoadAsync_LocksStartAtLoginWithANote_WhenTheDataFolderIsOverridden()
    {
        // Arrange
        _mocks.DataFolderMock.Setup(dataFolder => dataFolder.IsOverridden).Returns(true);

        // Act
        SettingsViewModel settings = await _mocks.CreateLoadedAsync();

        // Assert
        Assert.True(settings.IsDataFolderOverridden);
        Assert.False(settings.CanChangeStartAtLogin);
        Assert.Contains("UBUMPER_DATA_DIR", settings.StartAtLoginNote, StringComparison.Ordinal);
    }

    [Fact]
    public async Task LoadAsync_ShowsTheAboutDetails_WhenLoaded()
    {
        // Act
        SettingsViewModel settings = await _mocks.CreateLoadedAsync();

        // Assert
        Assert.Equal("1.4.0 (ready)", settings.CliStatusText);
        Assert.Equal(SettingsMocks.DataFolder, settings.DataFolderPath);
        Assert.False(string.IsNullOrWhiteSpace(settings.AppVersion));
        Assert.DoesNotContain('+', settings.AppVersion);
    }

    [Fact]
    public async Task LoadAsync_SaysTheCliIsTooOld_WhenItIs()
    {
        // Arrange
        _mocks.CheckCli
            .Setup(handler => handler.HandleAsync(It.IsAny<CheckCliAvailableRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<CheckCliAvailableResponse>.Success(new CheckCliAvailableResponse(CliAvailability.TooOld, new Version(1, 2, 0), new Version(1, 3))));

        // Act
        SettingsViewModel settings = await _mocks.CreateLoadedAsync();

        // Assert
        Assert.Equal("1.2.0 is too old: U-Bumper needs 1.3 or later", settings.CliStatusText);
    }

    [Fact]
    public async Task OpenCommands_OpenTheFolderAndPages_WhenClicked()
    {
        // Arrange
        SettingsViewModel settings = await _mocks.CreateLoadedAsync();

        // Act
        settings.OpenDataFolderCommand.Execute(null);
        settings.OpenRepositoryCommand.Execute(null);
        settings.OpenReadmeCommand.Execute(null);

        // Assert
        _mocks.FolderLauncher.Verify(launcher => launcher.Open(SettingsMocks.DataFolder), Times.Once);
        _mocks.UrlLauncher.Verify(launcher => launcher.Open(It.Is<Uri>(uri => uri.AbsoluteUri == "https://github.com/Byrniee/UBumper")), Times.Once); // Uri equality ignores the fragment.
        _mocks.UrlLauncher.Verify(launcher => launcher.Open(It.Is<Uri>(uri => uri.AbsoluteUri == "https://github.com/Byrniee/UBumper#readme")), Times.Once);
    }

    [Fact]
    public async Task LoadAsync_ShowsTheSavedThemeAndAccent_WhenTheyLoad()
    {
        // Arrange
        _mocks.Stored = UserPreferences.Default with { Theme = AppTheme.Dark, AccentColour = "#4F46E5" };

        // Act
        SettingsViewModel settings = await _mocks.CreateLoadedAsync();

        // Assert
        Assert.True(settings.IsDarkTheme);
        Assert.Equal("Indigo", settings.SelectedAccent?.Name);
        Assert.Equal(8, settings.AccentOptions.Count);
        Assert.False(settings.IsDirty);
    }

    [Fact]
    public async Task LoadAsync_AddsACustomSwatch_WhenTheSavedAccentIsNotAPreset()
    {
        // Arrange
        _mocks.Stored = UserPreferences.Default with { AccentColour = "#123456" };

        // Act
        SettingsViewModel settings = await _mocks.CreateLoadedAsync();

        // Assert
        Assert.Equal(9, settings.AccentOptions.Count);
        Assert.Equal(("Custom", "#123456"), (settings.SelectedAccent?.Name, settings.SelectedAccent?.Hex));
    }

    [Fact]
    public async Task SelectedAccent_PreviewsTheLookAndMarksTheFormChanged_WhenASwatchIsPicked()
    {
        // Arrange
        SettingsViewModel settings = await _mocks.CreateLoadedAsync();

        // Act
        settings.IsDarkTheme = true;
        settings.SelectedAccent = settings.AccentOptions.Single(option => option.Name == "Orange");

        // Assert
        _mocks.Appearance.Verify(appearance => appearance.Apply(AppTheme.Dark, "#B35300"), Times.Once);
        Assert.True(settings.IsDirty);
    }

    [Fact]
    public async Task OnClosed_PutsTheSavedLookBack_WhenThePreviewWasNotSaved()
    {
        // Arrange
        SettingsViewModel settings = await _mocks.CreateLoadedAsync();
        settings.IsLightTheme = true;
        settings.SelectedAccent = settings.AccentOptions.Single(option => option.Name == "Pink");

        // Act
        settings.CancelCommand.Execute(null);
        settings.OnClosed();

        // Assert
        _mocks.Appearance.Verify(appearance => appearance.Apply(AppTheme.System, "#1F7A69"), Times.Once);
    }

    [Fact]
    public async Task SaveAsync_SavesTheThemeAndAccentAndKeepsThem_WhenTheWindowCloses()
    {
        // Arrange
        SettingsViewModel settings = await _mocks.CreateLoadedAsync();
        settings.IsDarkTheme = true;
        settings.SelectedAccent = settings.AccentOptions.Single(option => option.Name == "Green");

        // Act
        await settings.SaveCommand.ExecuteAsync(null);
        settings.OnClosed();

        // Assert
        _mocks.UpdatePreferences.Verify(
            handler => handler.HandleAsync(It.Is<UpdatePreferencesRequest>(request => request.Theme == AppTheme.Dark && request.AccentColour == "#2D7D32"), It.IsAny<CancellationToken>()),
            Times.Once);
        _mocks.Appearance.Verify(appearance => appearance.Apply(AppTheme.System, It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task LoadAsync_ListsThePinnedProjectsByFolderName_WhenSomeArePinned()
    {
        // Arrange
        _mocks.Pinned.Add("C:/Projects/Racer");

        // Act
        SettingsViewModel settings = await _mocks.CreateLoadedAsync();

        // Assert
        PinnedProjectViewModel pinned = Assert.Single(settings.PinnedProjects);
        Assert.Equal("Racer", pinned.Name);
        Assert.False(settings.HasNoPinnedProjects);
    }

    [Fact]
    public async Task UnpinAsync_UnpinsRemovesTheEntryAndStartsACheck_WhenClicked()
    {
        // Arrange
        _mocks.Pinned.Add("C:/Projects/Racer");
        SettingsViewModel settings = await _mocks.CreateLoadedAsync();

        // Act
        await settings.UnpinCommand.ExecuteAsync(settings.PinnedProjects[0]);

        // Assert
        _mocks.SetPinned.Verify(handler => handler.HandleAsync(new SetProjectPinnedRequest("C:/Projects/Racer", false), It.IsAny<CancellationToken>()), Times.Once);
        Assert.Empty(settings.PinnedProjects);
        Assert.True(settings.HasNoPinnedProjects);
        _mocks.Trigger.Verify(trigger => trigger.RequestCheck(), Times.Once);
    }
}
