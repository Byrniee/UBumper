using FluentValidation;
using UBumper.Abstractions.Projects.SetProjectPinned;

namespace UBumper.Application.Projects.SetProjectPinned;

/// <summary>
/// Checks a request to pin or unpin a project.
/// </summary>
internal sealed class SetProjectPinnedValidator : AbstractValidator<SetProjectPinnedRequest>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SetProjectPinnedValidator"/> class.
    /// </summary>
    public SetProjectPinnedValidator()
    {
        RuleFor(request => request.ProjectPath).NotEmpty().WithMessage("Say which project to pin or unpin.");
    }
}
