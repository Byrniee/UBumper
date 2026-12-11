using FluentValidation;
using FluentValidation.Results;
using UBumper.Abstractions.Handlers;
using UBumper.Abstractions.Preferences.UpdatePreferences;
using UBumper.Application.Mapping;
using UBumper.Domain.Preferences;
using UBumper.Domain.Results;

namespace UBumper.Application.Preferences.UpdatePreferences;

/// <summary>
/// Validates and saves the user's settings.
/// </summary>
internal sealed class UpdatePreferencesHandler : IRequestHandler<UpdatePreferencesRequest, UpdatePreferencesResponse>
{
    private readonly IValidator<UpdatePreferencesRequest> _validator;
    private readonly IPreferencesStore _preferencesStore;

    /// <summary>
    /// Initializes a new instance of the <see cref="UpdatePreferencesHandler"/> class.
    /// </summary>
    /// <param name="validator">Validates the request.</param>
    /// <param name="preferencesStore">Saves the settings.</param>
    public UpdatePreferencesHandler(IValidator<UpdatePreferencesRequest> validator, IPreferencesStore preferencesStore)
    {
        _validator = validator;
        _preferencesStore = preferencesStore;
    }

    /// <inheritdoc />
    public async Task<OperationResult<UpdatePreferencesResponse>> HandleAsync(UpdatePreferencesRequest request, CancellationToken cancellationToken)
    {
        ValidationResult validation = await _validator.ValidateAsync(request, cancellationToken).ConfigureAwait(false);
        if (!validation.IsValid)
        {
            return OperationResult<UpdatePreferencesResponse>.Failure(validation.MapToOperationError());
        }

        UserPreferences preferences = request.MapToUserPreferences();
        OperationResult saved = await _preferencesStore.SaveAsync(preferences, cancellationToken).ConfigureAwait(false);
        return saved.IsSuccess
            ? OperationResult<UpdatePreferencesResponse>.Success(new UpdatePreferencesResponse(preferences))
            : OperationResult<UpdatePreferencesResponse>.Failure(saved.Error);
    }
}
