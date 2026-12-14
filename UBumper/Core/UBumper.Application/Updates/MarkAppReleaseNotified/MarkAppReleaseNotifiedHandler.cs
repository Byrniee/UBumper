using FluentValidation;
using FluentValidation.Results;
using UBumper.Abstractions.Handlers;
using UBumper.Abstractions.Updates.MarkAppReleaseNotified;
using UBumper.Application.Mapping;
using UBumper.Domain.Results;
using UBumper.Domain.Updates;

namespace UBumper.Application.Updates.MarkAppReleaseNotified;

/// <summary>
/// Records a release of U-Bumper as announced, so its notification is not shown again.
/// </summary>
internal sealed class MarkAppReleaseNotifiedHandler : IRequestHandler<MarkAppReleaseNotifiedRequest, MarkAppReleaseNotifiedResponse>
{
    private readonly IValidator<MarkAppReleaseNotifiedRequest> _validator;
    private readonly IUpdateStateStore _updateStateStore;

    /// <summary>
    /// Initializes a new instance of the <see cref="MarkAppReleaseNotifiedHandler"/> class.
    /// </summary>
    /// <param name="validator">Validates the request.</param>
    /// <param name="updateStateStore">Loads and saves the state.</param>
    public MarkAppReleaseNotifiedHandler(IValidator<MarkAppReleaseNotifiedRequest> validator, IUpdateStateStore updateStateStore)
    {
        _validator = validator;
        _updateStateStore = updateStateStore;
    }

    /// <inheritdoc />
    public async Task<OperationResult<MarkAppReleaseNotifiedResponse>> HandleAsync(MarkAppReleaseNotifiedRequest request, CancellationToken cancellationToken)
    {
        ValidationResult validation = await _validator.ValidateAsync(request, cancellationToken).ConfigureAwait(false);
        if (!validation.IsValid)
        {
            return OperationResult<MarkAppReleaseNotifiedResponse>.Failure(validation.MapToOperationError());
        }

        OperationResult<UpdateState> state = await _updateStateStore.LoadAsync(cancellationToken).ConfigureAwait(false);
        if (!state.IsSuccess)
        {
            return OperationResult<MarkAppReleaseNotifiedResponse>.Failure(state.Error);
        }

        OperationResult saved = await _updateStateStore
            .SaveAsync(state.Value.WithNotifiedAppRelease(request.Version), cancellationToken)
            .ConfigureAwait(false);
        return saved.IsSuccess
            ? OperationResult<MarkAppReleaseNotifiedResponse>.Success(new MarkAppReleaseNotifiedResponse(request.Version))
            : OperationResult<MarkAppReleaseNotifiedResponse>.Failure(saved.Error);
    }
}
