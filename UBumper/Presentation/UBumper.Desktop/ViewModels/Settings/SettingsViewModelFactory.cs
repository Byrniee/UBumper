using System.Reflection;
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

namespace UBumper.Desktop.ViewModels.Settings;

/// <summary>
/// Creates <see cref="SettingsViewModel"/> instances with their services.
/// </summary>
internal sealed class SettingsViewModelFactory : ISettingsViewModelFactory
{
    private readonly SettingsHandlers _handlers;
    private readonly IUrlLauncher _urlLauncher;
    private readonly IFolderLauncher _folderLauncher;
    private readonly IDataFolder _dataFolder;
    private readonly TimeProvider _timeProvider;
    private readonly IAppearance _appearance;
    private readonly IUpdateCheckTrigger _checkTrigger;

    /// <summary>
    /// Initializes a new instance of the <see cref="SettingsViewModelFactory"/> class.
    /// </summary>
    /// <param name="getPreferences">Loads the settings.</param>
    /// <param name="updatePreferences">Saves the settings.</param>
    /// <param name="listHiddenUpdates">Lists the skipped and snoozed versions.</param>
    /// <param name="unskipVersion">Offers a skipped version again.</param>
    /// <param name="unsnoozeUpdate">Ends a snooze.</param>
    /// <param name="checkCli">Reads the Unity CLI's version and status.</param>
    /// <param name="setProjectPinned">Unpins a project.</param>
    /// <param name="urlLauncher">Opens the GitHub pages.</param>
    /// <param name="folderLauncher">Opens the data folder.</param>
    /// <param name="dataFolder">The data folder.</param>
    /// <param name="timeProvider">Gives the local time zone for snooze times.</param>
    /// <param name="appearance">Previews and applies the theme and accent colour.</param>
    /// <param name="checkTrigger">Starts a check after a project is unpinned.</param>
    public SettingsViewModelFactory(
        IRequestHandler<GetPreferencesRequest, GetPreferencesResponse> getPreferences,
        IRequestHandler<UpdatePreferencesRequest, UpdatePreferencesResponse> updatePreferences,
        IRequestHandler<ListHiddenUpdatesRequest, ListHiddenUpdatesResponse> listHiddenUpdates,
        IRequestHandler<UnskipVersionRequest, UnskipVersionResponse> unskipVersion,
        IRequestHandler<UnsnoozeUpdateRequest, UnsnoozeUpdateResponse> unsnoozeUpdate,
        IRequestHandler<CheckCliAvailableRequest, CheckCliAvailableResponse> checkCli,
        IRequestHandler<SetProjectPinnedRequest, SetProjectPinnedResponse> setProjectPinned,
        IUrlLauncher urlLauncher,
        IFolderLauncher folderLauncher,
        IDataFolder dataFolder,
        TimeProvider timeProvider,
        IAppearance appearance,
        IUpdateCheckTrigger checkTrigger)
    {
        _handlers = new SettingsHandlers(getPreferences, updatePreferences, listHiddenUpdates, unskipVersion, unsnoozeUpdate, checkCli, setProjectPinned);
        _urlLauncher = urlLauncher;
        _folderLauncher = folderLauncher;
        _dataFolder = dataFolder;
        _timeProvider = timeProvider;
        _appearance = appearance;
        _checkTrigger = checkTrigger;
    }

    /// <inheritdoc />
    public SettingsViewModel Create()
    {
        return new SettingsViewModel(_handlers, _urlLauncher, _folderLauncher, _dataFolder.Path, _dataFolder.IsOverridden, ReadAppVersion(), _timeProvider, _appearance, _checkTrigger);
    }

    /// <summary>
    /// Reads U-Bumper's version from the assembly, without the source revision the SDK appends after a <c>+</c>.
    /// </summary>
    /// <returns>The version, such as <c>1.0.0</c>.</returns>
    internal static string ReadAppVersion()
    {
        Assembly assembly = typeof(SettingsViewModelFactory).Assembly;
        string? informational = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (!string.IsNullOrWhiteSpace(informational))
        {
            int plus = informational.IndexOf('+', StringComparison.Ordinal);
            return plus >= 0 ? informational[..plus] : informational;
        }

        return assembly.GetName().Version?.ToString(3) ?? "unknown";
    }
}
