using FluentValidation;
using FluentValidation.Results;
using UBumper.Abstractions.Handlers;
using UBumper.Abstractions.Updates.MarkMinorReleaseNotified;
using UBumper.Application.Mapping;
using UBumper.Domain.Results;
using UBumper.Domain.Updates;

namespace UBumper.Application.Updates.MarkMinorReleaseNotified;

/// <summary>
/// Records that a minor release's notice was shown, so later checks leave it out.
/// </summary>
internal sealed class MarkMinorReleaseNotifiedHandler : IRequestHandler<MarkMinorReleaseNotifiedRequest, MarkMinorReleaseNotifiedResponse>
{
    private readonly IValidator<MarkMinorReleaseNotifiedRequest> _validator;
    private readonly IUpdateStateStore _updateStateStore;

    /// <summary>
    /// Initializes a new instance of the <see cref="MarkMinorReleaseNotifiedHandler"/> class.
    /// </summary>
    /// <param name="validator">Validates the request.</param>
    /// <param name="updateStateStore">Loads and saves the announced lines.</param>
    public MarkMinorReleaseNotifiedHandler(IValidator<MarkMinorReleaseNotifiedRequest> validator, IUpdateStateStore updateStateStore)
    {
        _validator = validator;
        _updateStateStore = updateStateStore;
    }

    /// <inheritdoc />
    public async Task<OperationResult<MarkMinorReleaseNotifiedResponse>> HandleAsync(MarkMinorReleaseNotifiedRequest request, CancellationToken cancellationToken)
    {
        ValidationResult validation = await _validator.ValidateAsync(request, cancellationToken).ConfigureAwait(false);
        if (!validation.IsValid)
        {
            return OperationResult<MarkMinorReleaseNotifiedResponse>.Failure(validation.MapToOperationError());
        }

        OperationResult<UpdateState> state = await _updateStateStore.LoadAsync(cancellationToken).ConfigureAwait(false);
        if (!state.IsSuccess)
        {
            return OperationResult<MarkMinorReleaseNotifiedResponse>.Failure(state.Error);
        }

        OperationResult saved = await _updateStateStore
            .SaveAsync(state.Value.WithNotifiedMinorRelease(request.Line), cancellationToken)
            .ConfigureAwait(false);
        return saved.IsSuccess
            ? OperationResult<MarkMinorReleaseNotifiedResponse>.Success(new MarkMinorReleaseNotifiedResponse(request.Line))
            : OperationResult<MarkMinorReleaseNotifiedResponse>.Failure(saved.Error);
    }
}
