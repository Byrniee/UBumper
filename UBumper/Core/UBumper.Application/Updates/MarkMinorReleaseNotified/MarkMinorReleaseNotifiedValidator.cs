using FluentValidation;
using UBumper.Abstractions.Updates.MarkMinorReleaseNotified;

namespace UBumper.Application.Updates.MarkMinorReleaseNotified;

/// <summary>
/// Validates <see cref="MarkMinorReleaseNotifiedRequest"/>.
/// </summary>
internal sealed class MarkMinorReleaseNotifiedValidator : AbstractValidator<MarkMinorReleaseNotifiedRequest>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MarkMinorReleaseNotifiedValidator"/> class.
    /// </summary>
    public MarkMinorReleaseNotifiedValidator()
    {
        RuleFor(request => request.Line.Major).GreaterThan(0).WithMessage("The release line's major version must be positive.");
        RuleFor(request => request.Line.Minor).GreaterThanOrEqualTo(0).WithMessage("The release line's minor version cannot be negative.");
    }
}
