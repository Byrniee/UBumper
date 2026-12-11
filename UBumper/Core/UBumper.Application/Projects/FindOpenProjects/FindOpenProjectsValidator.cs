using FluentValidation;
using UBumper.Abstractions.Projects.FindOpenProjects;

namespace UBumper.Application.Projects.FindOpenProjects;

/// <summary>
/// Validates <see cref="FindOpenProjectsRequest"/>.
/// </summary>
internal sealed class FindOpenProjectsValidator : AbstractValidator<FindOpenProjectsRequest>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="FindOpenProjectsValidator"/> class.
    /// </summary>
    public FindOpenProjectsValidator()
    {
        RuleFor(request => request.ProjectPaths).NotNull().WithMessage("Say which projects to look for.");
        RuleForEach(request => request.ProjectPaths).NotEmpty().WithMessage("Every project needs a folder.");
    }
}
