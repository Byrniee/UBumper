using FluentValidation;
using UBumper.Abstractions.Updates.CheckForAppRelease;

namespace UBumper.Application.Updates.CheckForAppRelease;

/// <summary>
/// The request carries nothing, so there is nothing to check.
/// </summary>
internal sealed class CheckForAppReleaseValidator : AbstractValidator<CheckForAppReleaseRequest>
{
}
