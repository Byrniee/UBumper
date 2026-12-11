using FluentValidation;
using FluentValidation.Results;
using UBumper.Abstractions.Handlers;
using UBumper.Abstractions.Startup.SyncStartAtLogin;
using UBumper.Application.Mapping;
using UBumper.Domain.Preferences;
using UBumper.Domain.Results;

namespace UBumper.Application.Startup.SyncStartAtLogin;

/// <summary>
/// Makes the start-at-login entry match the saved setting. Run when U-Bumper starts, so an entry left pointing at
/// an old or moved copy is repaired, and one the user removed by hand comes back while the setting is on.
/// </summary>
internal sealed class SyncStartAtLoginHandler : IRequestHandler<SyncStartAtLoginRequest, SyncStartAtLoginResponse>
{
    private readonly IValidator<SyncStartAtLoginRequest> _validator;
    private readonly IPreferencesStore _preferencesStore;
    private readonly IStartAtLoginApplier _applier;

    /// <summary>
    /// Initializes a new instance of the <see cref="SyncStartAtLoginHandler"/> class.
    /// </summary>
    /// <param name="validator">Validates the request.</param>
    /// <param name="preferencesStore">Loads the setting.</param>
    /// <param name="applier">Changes the entry.</param>
    public SyncStartAtLoginHandler(IValidator<SyncStartAtLoginRequest> validator, IPreferencesStore preferencesStore, IStartAtLoginApplier applier)
    {
        _validator = validator;
        _preferencesStore = preferencesStore;
        _applier = applier;
    }

    /// <inheritdoc />
    public async Task<OperationResult<SyncStartAtLoginResponse>> HandleAsync(SyncStartAtLoginRequest request, CancellationToken cancellationToken)
    {
        ValidationResult validation = await _validator.ValidateAsync(request, cancellationToken).ConfigureAwait(false);
        if (!validation.IsValid)
        {
            return OperationResult<SyncStartAtLoginResponse>.Failure(validation.MapToOperationError());
        }

        OperationResult<UserPreferences> preferences = await _preferencesStore.LoadAsync(cancellationToken).ConfigureAwait(false);
        if (!preferences.IsSuccess)
        {
            return OperationResult<SyncStartAtLoginResponse>.Failure(preferences.Error);
        }

        bool enabled = preferences.Value.StartAtLogin;
        OperationResult<bool> applied = await _applier.ApplyAsync(enabled, cancellationToken).ConfigureAwait(false);
        return applied.IsSuccess
            ? OperationResult<SyncStartAtLoginResponse>.Success(new SyncStartAtLoginResponse(enabled, applied.Value))
            : OperationResult<SyncStartAtLoginResponse>.Failure(applied.Error);
    }
}
