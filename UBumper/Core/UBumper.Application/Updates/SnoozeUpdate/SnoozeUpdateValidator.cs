using FluentValidation;
using UBumper.Abstractions.Updates.SnoozeUpdate;

namespace UBumper.Application.Updates.SnoozeUpdate;

/// <summary>
/// Validates <see cref="SnoozeUpdateRequest"/>.
/// </summary>
internal sealed class SnoozeUpdateValidator : AbstractValidator<SnoozeUpdateRequest>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SnoozeUpdateValidator"/> class.
    /// </summary>
    public SnoozeUpdateValidator()
    {
        RuleFor(request => request.Target).NotNull().WithMessage("Say which version to snooze.");
        RuleFor(request => request.Duration).IsInEnum().WithMessage("Unknown snooze duration.");
    }
}
