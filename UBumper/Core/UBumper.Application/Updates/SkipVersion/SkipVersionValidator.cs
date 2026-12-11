using FluentValidation;
using UBumper.Abstractions.Updates.SkipVersion;

namespace UBumper.Application.Updates.SkipVersion;

/// <summary>
/// Validates <see cref="SkipVersionRequest"/>.
/// </summary>
internal sealed class SkipVersionValidator : AbstractValidator<SkipVersionRequest>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SkipVersionValidator"/> class.
    /// </summary>
    public SkipVersionValidator()
    {
        RuleFor(request => request.Version).NotNull().WithMessage("Say which version to skip.");
    }
}
