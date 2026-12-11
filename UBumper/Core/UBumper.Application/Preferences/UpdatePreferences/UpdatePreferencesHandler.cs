using FluentValidation;
using FluentValidation.Results;
using UBumper.Abstractions.Handlers;
using UBumper.Abstractions.Preferences.UpdatePreferences;
using UBumper.Abstractions.Updates.Monitoring;
using UBumper.Application.Mapping;
using UBumper.Application.Startup;
using UBumper.Domain.Preferences;
using UBumper.Domain.Results;

namespace UBumper.Application.Preferences.UpdatePreferences;

/// <summary>
/// Validates and saves the user's settings. The start-at-login entry is changed first: when the operating system
/// refuses, nothing is saved, so the saved setting never disagrees with it. A changed poll interval is passed on
/// to the background checks at once.
/// </summary>
internal sealed class UpdatePreferencesHandler : IRequestHandler<UpdatePreferencesRequest, UpdatePreferencesResponse>
{
    private readonly IValidator<UpdatePreferencesRequest> _validator;
    private readonly IPreferencesStore _preferencesStore;
    private readonly IStartAtLoginApplier _startAtLogin;
    private readonly IUpdateScheduleNotifier _scheduleNotifier;

    /// <summary>
    /// Initializes a new instance of the <see cref="UpdatePreferencesHandler"/> class.
    /// </summary>
    /// <param name="validator">Validates the request.</param>
    /// <param name="preferencesStore">Loads and saves the settings.</param>
    /// <param name="startAtLogin">Changes the start-at-login entry.</param>
    /// <param name="scheduleNotifier">Tells the background checks about a new poll interval.</param>
    public UpdatePreferencesHandler(
        IValidator<UpdatePreferencesRequest> validator,
        IPreferencesStore preferencesStore,
        IStartAtLoginApplier startAtLogin,
        IUpdateScheduleNotifier scheduleNotifier)
    {
        _validator = validator;
        _preferencesStore = preferencesStore;
        _startAtLogin = startAtLogin;
        _scheduleNotifier = scheduleNotifier;
    }

    /// <inheritdoc />
    public async Task<OperationResult<UpdatePreferencesResponse>> HandleAsync(UpdatePreferencesRequest request, CancellationToken cancellationToken)
    {
        ValidationResult validation = await _validator.ValidateAsync(request, cancellationToken).ConfigureAwait(false);
        if (!validation.IsValid)
        {
            return OperationResult<UpdatePreferencesResponse>.Failure(validation.MapToOperationError());
        }

        OperationResult<UserPreferences> previous = await _preferencesStore.LoadAsync(cancellationToken).ConfigureAwait(false);
        if (!previous.IsSuccess)
        {
            return OperationResult<UpdatePreferencesResponse>.Failure(previous.Error);
        }

        UserPreferences preferences = request.MapToUserPreferences();
        OperationResult<bool> applied = await _startAtLogin.ApplyAsync(preferences.StartAtLogin, cancellationToken).ConfigureAwait(false);
        if (!applied.IsSuccess)
        {
            return OperationResult<UpdatePreferencesResponse>.Failure(applied.Error);
        }

        OperationResult saved = await _preferencesStore.SaveAsync(preferences, cancellationToken).ConfigureAwait(false);
        if (!saved.IsSuccess)
        {
            if (applied.Value)
            {
                // Put the entry back as the still-saved setting has it. If that fails too, the sync at the next
                // start repairs it.
                await _startAtLogin.ApplyAsync(previous.Value.StartAtLogin, CancellationToken.None).ConfigureAwait(false);
            }

            return OperationResult<UpdatePreferencesResponse>.Failure(saved.Error);
        }

        if (previous.Value.PollInterval != preferences.PollInterval)
        {
            _scheduleNotifier.PollIntervalChanged();
        }

        return OperationResult<UpdatePreferencesResponse>.Success(new UpdatePreferencesResponse(preferences));
    }
}
