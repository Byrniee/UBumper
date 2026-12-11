using FluentValidation;
using FluentValidation.Results;
using UBumper.Abstractions.Handlers;
using UBumper.Abstractions.Projects.SetProjectPinned;
using UBumper.Application.Mapping;
using UBumper.Domain.Results;
using UBumper.Domain.Updates;

namespace UBumper.Application.Projects.SetProjectPinned;

/// <summary>
/// Pins a project to its editor or unpins it. A pinned project is left out of every patch offer until unpinned.
/// </summary>
internal sealed class SetProjectPinnedHandler : IRequestHandler<SetProjectPinnedRequest, SetProjectPinnedResponse>
{
    private readonly IValidator<SetProjectPinnedRequest> _validator;
    private readonly IUpdateStateStore _updateStateStore;

    /// <summary>
    /// Initializes a new instance of the <see cref="SetProjectPinnedHandler"/> class.
    /// </summary>
    /// <param name="validator">Checks the request.</param>
    /// <param name="updateStateStore">Holds the pinned projects.</param>
    public SetProjectPinnedHandler(IValidator<SetProjectPinnedRequest> validator, IUpdateStateStore updateStateStore)
    {
        _validator = validator;
        _updateStateStore = updateStateStore;
    }

    /// <inheritdoc />
    public async Task<OperationResult<SetProjectPinnedResponse>> HandleAsync(SetProjectPinnedRequest request, CancellationToken cancellationToken)
    {
        ValidationResult validation = await _validator.ValidateAsync(request, cancellationToken).ConfigureAwait(false);
        if (!validation.IsValid)
        {
            return OperationResult<SetProjectPinnedResponse>.Failure(validation.MapToOperationError());
        }

        OperationResult<UpdateState> state = await _updateStateStore.LoadAsync(cancellationToken).ConfigureAwait(false);
        if (!state.IsSuccess)
        {
            return OperationResult<SetProjectPinnedResponse>.Failure(state.Error);
        }

        SetProjectPinnedResponse response = new(request.ProjectPath, request.IsPinned);
        if (state.Value.IsPinned(request.ProjectPath) == request.IsPinned)
        {
            return OperationResult<SetProjectPinnedResponse>.Success(response);
        }

        OperationResult saved = await _updateStateStore
            .SaveAsync(state.Value.WithPinned(request.ProjectPath, request.IsPinned), cancellationToken)
            .ConfigureAwait(false);
        return saved.IsSuccess
            ? OperationResult<SetProjectPinnedResponse>.Success(response)
            : OperationResult<SetProjectPinnedResponse>.Failure(saved.Error);
    }
}
