using FluentValidation;
using FluentValidation.Results;
using UBumper.Abstractions.Handlers;
using UBumper.Abstractions.Updates.Monitoring;
using UBumper.Abstractions.Updates.UnsnoozeUpdate;
using UBumper.Application.Mapping;
using UBumper.Domain.Results;
using UBumper.Domain.Updates;

namespace UBumper.Application.Updates.UnsnoozeUpdate;

/// <summary>
/// Ends a patch release's snooze now, then asks for a check so it can come back at once.
/// </summary>
internal sealed class UnsnoozeUpdateHandler : IRequestHandler<UnsnoozeUpdateRequest, UnsnoozeUpdateResponse>
{
    private readonly IValidator<UnsnoozeUpdateRequest> _validator;
    private readonly IUpdateStateStore _updateStateStore;
    private readonly IUpdateCheckTrigger _checkTrigger;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="UnsnoozeUpdateHandler"/> class.
    /// </summary>
    /// <param name="validator">Validates the request.</param>
    /// <param name="updateStateStore">Loads and saves the snoozes.</param>
    /// <param name="checkTrigger">Starts a check.</param>
    /// <param name="timeProvider">Gives the current time, to tell running snoozes from ended ones.</param>
    public UnsnoozeUpdateHandler(
        IValidator<UnsnoozeUpdateRequest> validator,
        IUpdateStateStore updateStateStore,
        IUpdateCheckTrigger checkTrigger,
        TimeProvider timeProvider)
    {
        _validator = validator;
        _updateStateStore = updateStateStore;
        _checkTrigger = checkTrigger;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public async Task<OperationResult<UnsnoozeUpdateResponse>> HandleAsync(UnsnoozeUpdateRequest request, CancellationToken cancellationToken)
    {
        ValidationResult validation = await _validator.ValidateAsync(request, cancellationToken).ConfigureAwait(false);
        if (!validation.IsValid)
        {
            return OperationResult<UnsnoozeUpdateResponse>.Failure(validation.MapToOperationError());
        }

        OperationResult<UpdateState> state = await _updateStateStore.LoadAsync(cancellationToken).ConfigureAwait(false);
        if (!state.IsSuccess)
        {
            return OperationResult<UnsnoozeUpdateResponse>.Failure(state.Error);
        }

        bool isSnoozed = state.Value.SnoozesUntilOpened.ContainsKey(request.Version)
            || (state.Value.Snoozes.TryGetValue(request.Version, out DateTimeOffset until) && until > _timeProvider.GetUtcNow());
        if (!isSnoozed)
        {
            return OperationResult<UnsnoozeUpdateResponse>.Failure(ErrorKind.NotFound, $"{request.Version} is not snoozed.");
        }

        OperationResult saved = await _updateStateStore
            .SaveAsync(state.Value.WithoutSnooze(request.Version), cancellationToken)
            .ConfigureAwait(false);
        if (!saved.IsSuccess)
        {
            return OperationResult<UnsnoozeUpdateResponse>.Failure(saved.Error);
        }

        bool checkStarted = _checkTrigger.RequestCheck();
        return OperationResult<UnsnoozeUpdateResponse>.Success(new UnsnoozeUpdateResponse(request.Version, checkStarted));
    }
}
