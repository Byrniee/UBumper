using FluentValidation;
using FluentValidation.Results;
using UBumper.Abstractions.Handlers;
using UBumper.Abstractions.Projects.FindOpenProjects;
using UBumper.Application.Mapping;
using UBumper.Domain.Editors;
using UBumper.Domain.Projects;
using UBumper.Domain.Results;

namespace UBumper.Application.Projects.FindOpenProjects;

/// <summary>
/// Finds which projects a running Unity editor has open.
/// </summary>
internal sealed class FindOpenProjectsHandler : IRequestHandler<FindOpenProjectsRequest, FindOpenProjectsResponse>
{
    private readonly IValidator<FindOpenProjectsRequest> _validator;
    private readonly IProjectRegistry _projectRegistry;

    /// <summary>
    /// Initializes a new instance of the <see cref="FindOpenProjectsHandler"/> class.
    /// </summary>
    /// <param name="validator">Validates the request.</param>
    /// <param name="projectRegistry">Lists the running editors.</param>
    public FindOpenProjectsHandler(IValidator<FindOpenProjectsRequest> validator, IProjectRegistry projectRegistry)
    {
        _validator = validator;
        _projectRegistry = projectRegistry;
    }

    /// <inheritdoc />
    public async Task<OperationResult<FindOpenProjectsResponse>> HandleAsync(FindOpenProjectsRequest request, CancellationToken cancellationToken)
    {
        ValidationResult validation = await _validator.ValidateAsync(request, cancellationToken).ConfigureAwait(false);
        if (!validation.IsValid)
        {
            return OperationResult<FindOpenProjectsResponse>.Failure(validation.MapToOperationError());
        }

        OperationResult<IReadOnlyList<RunningEditor>> running = await _projectRegistry.GetRunningEditorsAsync(cancellationToken).ConfigureAwait(false);
        if (!running.IsSuccess)
        {
            return OperationResult<FindOpenProjectsResponse>.Failure(running.Error);
        }

        HashSet<string> open = ProjectPaths.ToSet(running.Value.Select(editor => editor.ProjectPath));
        List<string> matches = request.ProjectPaths.Where(path => open.Contains(ProjectPaths.Normalize(path))).ToList();
        return OperationResult<FindOpenProjectsResponse>.Success(new FindOpenProjectsResponse(matches));
    }
}
