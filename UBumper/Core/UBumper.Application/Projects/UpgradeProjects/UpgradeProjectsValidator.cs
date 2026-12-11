using FluentValidation;
using UBumper.Abstractions.Projects.UpgradeProjects;

namespace UBumper.Application.Projects.UpgradeProjects;

/// <summary>
/// Validates <see cref="UpgradeProjectsRequest"/>.
/// </summary>
internal sealed class UpgradeProjectsValidator : AbstractValidator<UpgradeProjectsRequest>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="UpgradeProjectsValidator"/> class.
    /// </summary>
    public UpgradeProjectsValidator()
    {
        RuleFor(request => request.Target).NotNull().WithMessage("Say which version to move the projects to.");
        RuleFor(request => request.Projects).NotEmpty().WithMessage("Choose at least one project to move.");
        RuleForEach(request => request.Projects)
            .Must(item => item is not null && !string.IsNullOrWhiteSpace(item.Path))
            .WithMessage("Every project needs a folder.")
            .Must(item => item is null || Enum.IsDefined(item.Mode))
            .WithMessage("Every project needs Quick or Full.");
        RuleFor(request => request.Projects)
            .Must(HaveDistinctPaths)
            .When(request => request.Projects is not null)
            .WithMessage("A project is listed twice.");
    }

    private static bool HaveDistinctPaths(IReadOnlyList<ProjectUpgradeItem> projects)
    {
        List<string> paths = projects
            .Where(item => item is not null && !string.IsNullOrWhiteSpace(item.Path))
            .Select(item => ProjectPaths.Normalize(item.Path))
            .ToList();
        return paths.Distinct(ProjectPaths.Comparer).Count() == paths.Count;
    }
}
