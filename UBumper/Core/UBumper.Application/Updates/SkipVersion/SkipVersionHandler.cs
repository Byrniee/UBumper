using FluentValidation;
using FluentValidation.Results;
using UBumper.Abstractions.Handlers;
using UBumper.Abstractions.Updates.SkipVersion;
using UBumper.Application.Mapping;
using UBumper.Domain.Results;
using UBumper.Domain.Updates;

namespace UBumper.Application.Updates.SkipVersion;

/// <summary>
/// Records that the user never wants a patch release offered again, and drops any snooze of it.
/// </summary>
internal sealed class SkipVersionHandler : IRequestHandler<SkipVersionRequest, SkipVersionResponse>
{
    private readonly IValidator<SkipVersionRequest> _validator;
    private readonly IUpdateStateStore _updateStateStore;

    /// <summary>
    /// Initializes a new instance of the <see cref="SkipVersionHandler"/> class.
    /// </summary>
    /// <param name="validator">Validates the request.</param>
    /// <param name="updateStateStore">Loads and saves the skipped versions.</param>
    public SkipVersionHandler(IValidator<SkipVersionRequest> validator, IUpdateStateStore updateStateStore)
    {
        _validator = validator;
        _updateStateStore = updateStateStore;
    }

    /// <inheritdoc />
    public async Task<OperationResult<SkipVersionResponse>> HandleAsync(SkipVersionRequest request, CancellationToken cancellationToken)
    {
        ValidationResult validation = await _validator.ValidateAsync(request, cancellationToken).ConfigureAwait(false);
        if (!validation.IsValid)
        {
            return OperationResult<SkipVersionResponse>.Failure(validation.MapToOperationError());
        }

        OperationResult<UpdateState> state = await _updateStateStore.LoadAsync(cancellationToken).ConfigureAwait(false);
        if (!state.IsSuccess)
        {
            return OperationResult<SkipVersionResponse>.Failure(state.Error);
        }

        OperationResult saved = await _updateStateStore
            .SaveAsync(state.Value.WithSkipped(request.Version), cancellationToken)
            .ConfigureAwait(false);
        return saved.IsSuccess
            ? OperationResult<SkipVersionResponse>.Success(new SkipVersionResponse(request.Version))
            : OperationResult<SkipVersionResponse>.Failure(saved.Error);
    }
}
