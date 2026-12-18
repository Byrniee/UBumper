using Moq;
using UBumper.Abstractions.Cli.CheckCliAvailable;
using UBumper.Abstractions.Handlers;
using UBumper.Abstractions.Platform;
using UBumper.Abstractions.Preferences.GetPreferences;
using UBumper.Abstractions.Preferences.UpdatePreferences;
using UBumper.Abstractions.Projects.SetProjectPinned;
using UBumper.Abstractions.Updates.ListHiddenUpdates;
using UBumper.Abstractions.Updates.Monitoring;
using UBumper.Abstractions.Updates.UnskipVersion;
using UBumper.Abstractions.Updates.UnsnoozeUpdate;
using UBumper.Desktop.Services;
using UBumper.Desktop.ViewModels.Settings;
using UBumper.Domain.Preferences;
using UBumper.Domain.Results;
using UBumper.Domain.Versions;

namespace UBumper.Desktop.Tests.TestSupport;

/// <summary>
/// The mocked use cases and services the Settings window calls, with successful defaults: the default settings,
/// nothing hidden and a ready Unity CLI.
/// </summary>
internal sealed class SettingsMocks
{
    public const string DataFolder = "/home/test/.config/ubumper";

    public SettingsMocks()
    {
        GetPreferences
            .Setup(handler => handler.HandleAsync(It.IsAny<GetPreferencesRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => OperationResult<GetPreferencesResponse>.Success(new GetPreferencesResponse(Stored)));
        UpdatePreferences
            .Setup(handler => handler.HandleAsync(It.IsAny<UpdatePreferencesRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((UpdatePreferencesRequest request, CancellationToken _) =>
            {
                Stored = new UserPreferences(request.PollInterval, request.RemoveOldEditors, request.DefaultUpgradeMode, request.StartAtLogin, request.NotifyAboutMinorReleases)
                {
                    NotifyAboutAppReleases = request.NotifyAboutAppReleases,
                    Theme = request.Theme,
                    AccentColour = request.AccentColour,
                };
                return OperationResult<UpdatePreferencesResponse>.Success(new UpdatePreferencesResponse(Stored));
            });
        ListHidden
            .Setup(handler => handler.HandleAsync(It.IsAny<ListHiddenUpdatesRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => OperationResult<ListHiddenUpdatesResponse>.Success(new ListHiddenUpdatesResponse(Skipped, Snoozes) { PinnedProjects = Pinned }));
        Unskip
            .Setup(handler => handler.HandleAsync(It.IsAny<UnskipVersionRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((UnskipVersionRequest request, CancellationToken _) =>
                OperationResult<UnskipVersionResponse>.Success(new UnskipVersionResponse(request.Version, true)));
        Unsnooze
            .Setup(handler => handler.HandleAsync(It.IsAny<UnsnoozeUpdateRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((UnsnoozeUpdateRequest request, CancellationToken _) =>
                OperationResult<UnsnoozeUpdateResponse>.Success(new UnsnoozeUpdateResponse(request.Version, true)));
        CheckCli
            .Setup(handler => handler.HandleAsync(It.IsAny<CheckCliAvailableRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<CheckCliAvailableResponse>.Success(new CheckCliAvailableResponse(CliAvailability.Available, new Version(1, 4, 0), new Version(1, 3))));
        SetPinned
            .Setup(handler => handler.HandleAsync(It.IsAny<SetProjectPinnedRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((SetProjectPinnedRequest request, CancellationToken _) =>
                OperationResult<SetProjectPinnedResponse>.Success(new SetProjectPinnedResponse(request.ProjectPath, request.IsPinned)));
        Trigger.Setup(trigger => trigger.RequestCheck()).Returns(true);
        UrlLauncher.Setup(launcher => launcher.Open(It.IsAny<Uri>())).Returns(true);
        FolderLauncher.Setup(launcher => launcher.Open(It.IsAny<string>())).Returns(true);
    }

    public UserPreferences Stored { get; set; } = UserPreferences.Default;

    public List<EditorVersion> Skipped { get; } = [];

    public List<SnoozedUpdate> Snoozes { get; } = [];

    public List<string> Pinned { get; } = [];

    public Mock<IRequestHandler<SetProjectPinnedRequest, SetProjectPinnedResponse>> SetPinned { get; } = new();

    public Mock<IAppearance> Appearance { get; } = new();

    public Mock<IUpdateCheckTrigger> Trigger { get; } = new();

    public Mock<IRequestHandler<GetPreferencesRequest, GetPreferencesResponse>> GetPreferences { get; } = new();

    public Mock<IRequestHandler<UpdatePreferencesRequest, UpdatePreferencesResponse>> UpdatePreferences { get; } = new();

    public Mock<IRequestHandler<ListHiddenUpdatesRequest, ListHiddenUpdatesResponse>> ListHidden { get; } = new();

    public Mock<IRequestHandler<UnskipVersionRequest, UnskipVersionResponse>> Unskip { get; } = new();

    public Mock<IRequestHandler<UnsnoozeUpdateRequest, UnsnoozeUpdateResponse>> Unsnooze { get; } = new();

    public Mock<IRequestHandler<CheckCliAvailableRequest, CheckCliAvailableResponse>> CheckCli { get; } = new();

    public Mock<IUrlLauncher> UrlLauncher { get; } = new();

    public Mock<IFolderLauncher> FolderLauncher { get; } = new();

    public Mock<IDataFolder> DataFolderMock { get; } = CreateDataFolder();

    public SettingsViewModelFactory Factory => new(
        GetPreferences.Object,
        UpdatePreferences.Object,
        ListHidden.Object,
        Unskip.Object,
        Unsnooze.Object,
        CheckCli.Object,
        SetPinned.Object,
        UrlLauncher.Object,
        FolderLauncher.Object,
        DataFolderMock.Object,
        new FixedTimeProvider(),
        Appearance.Object,
        Trigger.Object);

    public async Task<SettingsViewModel> CreateLoadedAsync()
    {
        SettingsViewModel settings = Factory.Create();
        await settings.LoadCommand.ExecuteAsync(null);
        return settings;
    }

    private static Mock<IDataFolder> CreateDataFolder()
    {
        Mock<IDataFolder> folder = new();
        folder.Setup(dataFolder => dataFolder.Path).Returns(DataFolder);
        folder.Setup(dataFolder => dataFolder.IsOverridden).Returns(false);
        return folder;
    }
}
