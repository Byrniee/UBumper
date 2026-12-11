using FluentValidation;
using FluentValidation.Results;
using UBumper.Abstractions.Handlers;
using UBumper.Abstractions.Preferences.GetPreferences;
using UBumper.Application.Mapping;
using UBumper.Domain.Preferences;
using UBumper.Domain.Results;

namespace UBumper.Application.Preferences.GetPreferences;

/// <summary>
/// Returns the user's settings, or the defaults when none were saved.
/// </summary>
internal sealed class GetPreferencesHandler : IRequestHandler<GetPreferencesRequest, GetPreferencesResponse>
{
    private readonly IValidator<GetPreferencesRequest> _validator;
    private readonly IPreferencesStore _preferencesStore;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetPreferencesHandler"/> class.
    /// </summary>
    /// <param name="validator">Validates the request.</param>
    /// <param name="preferencesStore">Loads the settings.</param>
    public GetPreferencesHandler(IValidator<GetPreferencesRequest> validator, IPreferencesStore preferencesStore)
    {
        _validator = validator;
        _preferencesStore = preferencesStore;
    }

    /// <inheritdoc />
    public async Task<OperationResult<GetPreferencesResponse>> HandleAsync(GetPreferencesRequest request, CancellationToken cancellationToken)
    {
        ValidationResult validation = await _validator.ValidateAsync(request, cancellationToken).ConfigureAwait(false);
        if (!validation.IsValid)
        {
            return OperationResult<GetPreferencesResponse>.Failure(validation.MapToOperationError());
        }

        OperationResult<UserPreferences> preferences = await _preferencesStore.LoadAsync(cancellationToken).ConfigureAwait(false);
        return preferences.IsSuccess
            ? OperationResult<GetPreferencesResponse>.Success(new GetPreferencesResponse(preferences.Value))
            : OperationResult<GetPreferencesResponse>.Failure(preferences.Error);
    }
}
