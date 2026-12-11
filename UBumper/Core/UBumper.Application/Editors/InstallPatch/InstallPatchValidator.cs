using FluentValidation;
using UBumper.Abstractions.Editors.InstallPatch;

namespace UBumper.Application.Editors.InstallPatch;

/// <summary>
/// Validates <see cref="InstallPatchRequest"/>.
/// </summary>
internal sealed class InstallPatchValidator : AbstractValidator<InstallPatchRequest>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="InstallPatchValidator"/> class.
    /// </summary>
    public InstallPatchValidator()
    {
        RuleFor(request => request.Target).NotNull().WithMessage("Say which version to install.");
        RuleFor(request => request.InstalledVersion)
            .Must((request, installed) => installed!.ReleaseLine == request.Target.ReleaseLine && installed < request.Target)
            .When(request => request.InstalledVersion is not null && request.Target is not null)
            .WithMessage(request => $"Unity {request.InstalledVersion} cannot be upgraded to {request.Target}: it must be an older patch in the same release line.");
    }
}
