using FluentValidation;
using UBumper.Abstractions.Updates.MarkAppReleaseNotified;

namespace UBumper.Application.Updates.MarkAppReleaseNotified;

/// <summary>
/// Validates <see cref="MarkAppReleaseNotifiedRequest"/>.
/// </summary>
internal sealed class MarkAppReleaseNotifiedValidator : AbstractValidator<MarkAppReleaseNotifiedRequest>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MarkAppReleaseNotifiedValidator"/> class.
    /// </summary>
    public MarkAppReleaseNotifiedValidator()
    {
        RuleFor(request => request.Version).NotNull().WithMessage("Say which version was announced.");
    }
}
