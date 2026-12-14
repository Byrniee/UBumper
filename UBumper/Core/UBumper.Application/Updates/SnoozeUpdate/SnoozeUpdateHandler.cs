using FluentValidation;
using FluentValidation.Results;
using UBumper.Abstractions.Handlers;
using UBumper.Abstractions.Updates.SnoozeUpdate;
using UBumper.Application.Mapping;
using UBumper.Domain.Results;
using UBumper.Domain.Updates;

namespace UBumper.Application.Updates.SnoozeUpdate;

/// <summary>
/// Hides a patch release's notification until later: one hour, tonight (20:00 local, or one hour from now when
/// that has passed), tomorrow (09:00 local), or until a project on its release line is opened.
/// </summary>
internal sealed class SnoozeUpdateHandler : IRequestHandler<SnoozeUpdateRequest, SnoozeUpdateResponse>
{
    /// <summary>
    /// The local hour a "tonight" snooze ends.
    /// </summary>
    internal const int TonightHour = 20;

    /// <summary>
    /// The local hour a "tomorrow" snooze ends.
    /// </summary>
    internal const int TomorrowHour = 9;

    private readonly IValidator<SnoozeUpdateRequest> _validator;
    private readonly IUpdateStateStore _updateStateStore;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="SnoozeUpdateHandler"/> class.
    /// </summary>
    /// <param name="validator">Validates the request.</param>
    /// <param name="updateStateStore">Loads and saves the snoozes.</param>
    /// <param name="timeProvider">Gives the current time and the local time zone.</param>
    public SnoozeUpdateHandler(IValidator<SnoozeUpdateRequest> validator, IUpdateStateStore updateStateStore, TimeProvider timeProvider)
    {
        _validator = validator;
        _updateStateStore = updateStateStore;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public async Task<OperationResult<SnoozeUpdateResponse>> HandleAsync(SnoozeUpdateRequest request, CancellationToken cancellationToken)
    {
        ValidationResult validation = await _validator.ValidateAsync(request, cancellationToken).ConfigureAwait(false);
        if (!validation.IsValid)
        {
            return OperationResult<SnoozeUpdateResponse>.Failure(validation.MapToOperationError());
        }

        OperationResult<UpdateState> state = await _updateStateStore.LoadAsync(cancellationToken).ConfigureAwait(false);
        if (!state.IsSuccess)
        {
            return OperationResult<SnoozeUpdateResponse>.Failure(state.Error);
        }

        DateTimeOffset now = _timeProvider.GetUtcNow();
        DateTimeOffset? until = request.Duration == SnoozeDuration.UntilProjectOpened
            ? null
            : SnoozeEnd(request.Duration, now, _timeProvider.LocalTimeZone);
        UpdateState snoozed = until is DateTimeOffset end
            ? state.Value.WithSnooze(request.Target, end, now)
            : state.Value.WithSnoozeUntilOpened(request.Target, now);
        OperationResult saved = await _updateStateStore
            .SaveAsync(snoozed, cancellationToken)
            .ConfigureAwait(false);
        return saved.IsSuccess
            ? OperationResult<SnoozeUpdateResponse>.Success(new SnoozeUpdateResponse(request.Target, until))
            : OperationResult<SnoozeUpdateResponse>.Failure(saved.Error);
    }

    private static DateTimeOffset SnoozeEnd(SnoozeDuration duration, DateTimeOffset now, TimeZoneInfo zone)
    {
        DateTime today = TimeZoneInfo.ConvertTime(now, zone).Date;
        switch (duration)
        {
            case SnoozeDuration.Tonight:
                DateTimeOffset tonight = AtLocalHour(today, TonightHour, zone);
                return tonight > now ? tonight : now.AddHours(1);
            case SnoozeDuration.Tomorrow:
                return AtLocalHour(today.AddDays(1), TomorrowHour, zone);
            default:
                return now.AddHours(1);
        }
    }

    private static DateTimeOffset AtLocalHour(DateTime date, int hour, TimeZoneInfo zone)
    {
        DateTime local = DateTime.SpecifyKind(date.AddHours(hour), DateTimeKind.Unspecified);

        // A clock change can skip the hour; move on until the local time exists.
        while (zone.IsInvalidTime(local))
        {
            local = local.AddMinutes(30);
        }

        return new DateTimeOffset(local, zone.GetUtcOffset(local)).ToUniversalTime();
    }
}
