using FluentValidation;
using FluentValidation.Results;
using UBumper.Abstractions.Handlers;
using UBumper.Abstractions.Updates.ListHiddenUpdates;
using UBumper.Application.Mapping;
using UBumper.Domain.Results;
using UBumper.Domain.Updates;

namespace UBumper.Application.Updates.ListHiddenUpdates;

/// <summary>
/// Lists the skipped patch releases and the snoozes still running.
/// </summary>
internal sealed class ListHiddenUpdatesHandler : IRequestHandler<ListHiddenUpdatesRequest, ListHiddenUpdatesResponse>
{
    private readonly IValidator<ListHiddenUpdatesRequest> _validator;
    private readonly IUpdateStateStore _updateStateStore;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="ListHiddenUpdatesHandler"/> class.
    /// </summary>
    /// <param name="validator">Validates the request.</param>
    /// <param name="updateStateStore">Loads the skips and snoozes.</param>
    /// <param name="timeProvider">Gives the current time, to leave out ended snoozes.</param>
    public ListHiddenUpdatesHandler(IValidator<ListHiddenUpdatesRequest> validator, IUpdateStateStore updateStateStore, TimeProvider timeProvider)
    {
        _validator = validator;
        _updateStateStore = updateStateStore;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public async Task<OperationResult<ListHiddenUpdatesResponse>> HandleAsync(ListHiddenUpdatesRequest request, CancellationToken cancellationToken)
    {
        ValidationResult validation = await _validator.ValidateAsync(request, cancellationToken).ConfigureAwait(false);
        if (!validation.IsValid)
        {
            return OperationResult<ListHiddenUpdatesResponse>.Failure(validation.MapToOperationError());
        }

        OperationResult<UpdateState> state = await _updateStateStore.LoadAsync(cancellationToken).ConfigureAwait(false);
        return state.IsSuccess
            ? OperationResult<ListHiddenUpdatesResponse>.Success(state.Value.MapToListHiddenUpdatesResponse(_timeProvider.GetUtcNow()))
            : OperationResult<ListHiddenUpdatesResponse>.Failure(state.Error);
    }
}
