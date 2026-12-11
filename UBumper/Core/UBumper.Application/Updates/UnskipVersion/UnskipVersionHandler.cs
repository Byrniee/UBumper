using FluentValidation;
using FluentValidation.Results;
using UBumper.Abstractions.Handlers;
using UBumper.Abstractions.Updates.Monitoring;
using UBumper.Abstractions.Updates.UnskipVersion;
using UBumper.Application.Mapping;
using UBumper.Domain.Results;
using UBumper.Domain.Updates;

namespace UBumper.Application.Updates.UnskipVersion;

/// <summary>
/// Offers a skipped patch release again, then asks for a check so it can come back at once.
/// </summary>
internal sealed class UnskipVersionHandler : IRequestHandler<UnskipVersionRequest, UnskipVersionResponse>
{
    private readonly IValidator<UnskipVersionRequest> _validator;
    private readonly IUpdateStateStore _updateStateStore;
    private readonly IUpdateCheckTrigger _checkTrigger;

    /// <summary>
    /// Initializes a new instance of the <see cref="UnskipVersionHandler"/> class.
    /// </summary>
    /// <param name="validator">Validates the request.</param>
    /// <param name="updateStateStore">Loads and saves the skips.</param>
    /// <param name="checkTrigger">Starts a check.</param>
    public UnskipVersionHandler(IValidator<UnskipVersionRequest> validator, IUpdateStateStore updateStateStore, IUpdateCheckTrigger checkTrigger)
    {
        _validator = validator;
        _updateStateStore = updateStateStore;
        _checkTrigger = checkTrigger;
    }

    /// <inheritdoc />
    public async Task<OperationResult<UnskipVersionResponse>> HandleAsync(UnskipVersionRequest request, CancellationToken cancellationToken)
    {
        ValidationResult validation = await _validator.ValidateAsync(request, cancellationToken).ConfigureAwait(false);
        if (!validation.IsValid)
        {
            return OperationResult<UnskipVersionResponse>.Failure(validation.MapToOperationError());
        }

        OperationResult<UpdateState> state = await _updateStateStore.LoadAsync(cancellationToken).ConfigureAwait(false);
        if (!state.IsSuccess)
        {
            return OperationResult<UnskipVersionResponse>.Failure(state.Error);
        }

        if (!state.Value.IsSkipped(request.Version))
        {
            return OperationResult<UnskipVersionResponse>.Failure(ErrorKind.NotFound, $"{request.Version} is not skipped.");
        }

        OperationResult saved = await _updateStateStore
            .SaveAsync(state.Value.WithoutSkipped(request.Version), cancellationToken)
            .ConfigureAwait(false);
        if (!saved.IsSuccess)
        {
            return OperationResult<UnskipVersionResponse>.Failure(saved.Error);
        }

        bool checkStarted = _checkTrigger.RequestCheck();
        return OperationResult<UnskipVersionResponse>.Success(new UnskipVersionResponse(request.Version, checkStarted));
    }
}
