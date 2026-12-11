using FluentValidation;
using UBumper.Abstractions.Updates.UnsnoozeUpdate;

namespace UBumper.Application.Updates.UnsnoozeUpdate;

/// <summary>
/// Validates <see cref="UnsnoozeUpdateRequest"/>.
/// </summary>
internal sealed class UnsnoozeUpdateValidator : AbstractValidator<UnsnoozeUpdateRequest>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="UnsnoozeUpdateValidator"/> class.
    /// </summary>
    public UnsnoozeUpdateValidator()
    {
        RuleFor(request => request.Version).NotNull().WithMessage("Say which version to offer again.");
    }
}
