using FluentValidation;
using UBumper.Abstractions.Updates.UnskipVersion;

namespace UBumper.Application.Updates.UnskipVersion;

/// <summary>
/// Validates <see cref="UnskipVersionRequest"/>.
/// </summary>
internal sealed class UnskipVersionValidator : AbstractValidator<UnskipVersionRequest>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="UnskipVersionValidator"/> class.
    /// </summary>
    public UnskipVersionValidator()
    {
        RuleFor(request => request.Version).NotNull().WithMessage("Say which version to offer again.");
    }
}
