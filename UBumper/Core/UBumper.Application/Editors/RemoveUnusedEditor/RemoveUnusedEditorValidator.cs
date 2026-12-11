using FluentValidation;
using UBumper.Abstractions.Editors.RemoveUnusedEditor;

namespace UBumper.Application.Editors.RemoveUnusedEditor;

/// <summary>
/// Validates <see cref="RemoveUnusedEditorRequest"/>.
/// </summary>
internal sealed class RemoveUnusedEditorValidator : AbstractValidator<RemoveUnusedEditorRequest>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="RemoveUnusedEditorValidator"/> class.
    /// </summary>
    public RemoveUnusedEditorValidator()
    {
        RuleFor(request => request.Version).NotNull().WithMessage("Say which editor to remove.");
        RuleFor(request => request.Target).NotNull().WithMessage("Say which version the projects moved to.");
    }
}
