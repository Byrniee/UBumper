using FluentValidation;
using FluentValidation.Results;
using UBumper.Abstractions.Handlers;
using UBumper.Abstractions.Updates.CheckForAppRelease;
using UBumper.Application.Mapping;
using UBumper.Domain.AppReleases;
using UBumper.Domain.Preferences;
using UBumper.Domain.Results;
using UBumper.Domain.Updates;

namespace UBumper.Application.Updates.CheckForAppRelease;

/// <summary>
/// Compares the newest published release of U-Bumper with the one running. Nothing is asked of the release source
/// when the user turned the check off.
/// </summary>
internal sealed class CheckForAppReleaseHandler : IRequestHandler<CheckForAppReleaseRequest, CheckForAppReleaseResponse>
{
    private readonly IValidator<CheckForAppReleaseRequest> _validator;
    private readonly IPreferencesStore _preferencesStore;
    private readonly IUpdateStateStore _updateStateStore;
    private readonly IAppReleaseSource _releaseSource;
    private readonly IRunningAppVersion _runningVersion;

    /// <summary>
    /// Initializes a new instance of the <see cref="CheckForAppReleaseHandler"/> class.
    /// </summary>
    /// <param name="validator">Validates the request.</param>
    /// <param name="preferencesStore">Loads the user's settings.</param>
    /// <param name="updateStateStore">Loads the announced release.</param>
    /// <param name="releaseSource">Reads the published releases.</param>
    /// <param name="runningVersion">Gives the running version.</param>
    public CheckForAppReleaseHandler(
        IValidator<CheckForAppReleaseRequest> validator,
        IPreferencesStore preferencesStore,
        IUpdateStateStore updateStateStore,
        IAppReleaseSource releaseSource,
        IRunningAppVersion runningVersion)
    {
        _validator = validator;
        _preferencesStore = preferencesStore;
        _updateStateStore = updateStateStore;
        _releaseSource = releaseSource;
        _runningVersion = runningVersion;
    }

    /// <inheritdoc />
    public async Task<OperationResult<CheckForAppReleaseResponse>> HandleAsync(CheckForAppReleaseRequest request, CancellationToken cancellationToken)
    {
        ValidationResult validation = await _validator.ValidateAsync(request, cancellationToken).ConfigureAwait(false);
        if (!validation.IsValid)
        {
            return OperationResult<CheckForAppReleaseResponse>.Failure(validation.MapToOperationError());
        }

        OperationResult<UserPreferences> preferences = await _preferencesStore.LoadAsync(cancellationToken).ConfigureAwait(false);
        if (!preferences.IsSuccess)
        {
            return OperationResult<CheckForAppReleaseResponse>.Failure(preferences.Error);
        }

        AppVersion? current = _runningVersion.Version;
        if (!preferences.Value.NotifyAboutAppReleases || current is null)
        {
            return NothingNewer();
        }

        OperationResult<AppRelease> latest = await _releaseSource.GetLatestAsync(cancellationToken).ConfigureAwait(false);
        if (!latest.IsSuccess)
        {
            return OperationResult<CheckForAppReleaseResponse>.Failure(latest.Error);
        }

        if (latest.Value.Version <= current)
        {
            return NothingNewer();
        }

        OperationResult<UpdateState> state = await _updateStateStore.LoadAsync(cancellationToken).ConfigureAwait(false);
        if (!state.IsSuccess)
        {
            return OperationResult<CheckForAppReleaseResponse>.Failure(state.Error);
        }

        AppVersion? notified = state.Value.NotifiedAppRelease;
        bool shouldNotify = notified is null || latest.Value.Version > notified;
        AvailableAppRelease release = latest.Value.MapToAvailableAppRelease(current);
        return OperationResult<CheckForAppReleaseResponse>.Success(new CheckForAppReleaseResponse(release, shouldNotify));
    }

    private static OperationResult<CheckForAppReleaseResponse> NothingNewer()
    {
        return OperationResult<CheckForAppReleaseResponse>.Success(new CheckForAppReleaseResponse(null, false));
    }
}
