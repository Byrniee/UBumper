using UBumper.Abstractions.Cli.CheckCliAvailable;
using UBumper.Abstractions.Handlers;
using UBumper.Abstractions.Preferences.GetPreferences;
using UBumper.Abstractions.Preferences.UpdatePreferences;
using UBumper.Abstractions.Projects.SetProjectPinned;
using UBumper.Abstractions.Updates.ListHiddenUpdates;
using UBumper.Abstractions.Updates.UnskipVersion;
using UBumper.Abstractions.Updates.UnsnoozeUpdate;

namespace UBumper.Desktop.ViewModels.Settings;

/// <summary>
/// The use cases the Settings window calls.
/// </summary>
/// <param name="GetPreferences">Loads the settings.</param>
/// <param name="UpdatePreferences">Saves the settings.</param>
/// <param name="ListHiddenUpdates">Lists the skipped and snoozed versions.</param>
/// <param name="UnskipVersion">Offers a skipped version again.</param>
/// <param name="UnsnoozeUpdate">Ends a snooze.</param>
/// <param name="CheckCli">Reads the Unity CLI's version and status.</param>
/// <param name="SetProjectPinned">Unpins a project.</param>
internal sealed record SettingsHandlers(
    IRequestHandler<GetPreferencesRequest, GetPreferencesResponse> GetPreferences,
    IRequestHandler<UpdatePreferencesRequest, UpdatePreferencesResponse> UpdatePreferences,
    IRequestHandler<ListHiddenUpdatesRequest, ListHiddenUpdatesResponse> ListHiddenUpdates,
    IRequestHandler<UnskipVersionRequest, UnskipVersionResponse> UnskipVersion,
    IRequestHandler<UnsnoozeUpdateRequest, UnsnoozeUpdateResponse> UnsnoozeUpdate,
    IRequestHandler<CheckCliAvailableRequest, CheckCliAvailableResponse> CheckCli,
    IRequestHandler<SetProjectPinnedRequest, SetProjectPinnedResponse> SetProjectPinned);
