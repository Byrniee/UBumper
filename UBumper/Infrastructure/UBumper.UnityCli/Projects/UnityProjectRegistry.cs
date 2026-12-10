using UBumper.Domain.Editors;
using UBumper.Domain.Projects;
using UBumper.Domain.Results;
using UBumper.UnityCli.Json;
using UBumper.UnityCli.Mapping;
using UBumper.UnityCli.Process;

namespace UBumper.UnityCli.Projects;

/// <summary>
/// Reads Unity Hub's project registry and the running editors through the <c>unity</c> CLI.
/// </summary>
internal sealed class UnityProjectRegistry : IProjectRegistry
{
    private readonly UnityCliClient _client;

    /// <summary>
    /// Initializes a new instance of the <see cref="UnityProjectRegistry"/> class.
    /// </summary>
    /// <param name="client">Runs CLI commands.</param>
    public UnityProjectRegistry(UnityCliClient client)
    {
        _client = client;
    }

    /// <inheritdoc />
    public async Task<OperationResult<IReadOnlyList<UnityProject>>> GetProjectsAsync(CancellationToken cancellationToken)
    {
        OperationResult<ItemListDto<ProjectDto>> result = await _client.ExecuteAsync(
            ["projects", "--all", "--long"],
            UnityCliJsonContext.Default.CliEnvelopeDtoItemListDtoProjectDto,
            CliTimeouts.Query,
            cancellationToken).ConfigureAwait(false);
        if (!result.IsSuccess)
        {
            return OperationResult<IReadOnlyList<UnityProject>>.Failure(result.Error);
        }

        List<UnityProject> projects = (result.Value.Items ?? [])
            .Select(dto => dto.MapToUnityProject())
            .OfType<UnityProject>()
            .ToList();
        return OperationResult<IReadOnlyList<UnityProject>>.Success(projects);
    }

    /// <inheritdoc />
    public async Task<OperationResult<IReadOnlyList<RunningEditor>>> GetRunningEditorsAsync(CancellationToken cancellationToken)
    {
        OperationResult<ItemListDto<RunningEditorDto>> result = await _client.ExecuteAsync(
            ["editors", "running"],
            UnityCliJsonContext.Default.CliEnvelopeDtoItemListDtoRunningEditorDto,
            CliTimeouts.Query,
            cancellationToken).ConfigureAwait(false);
        if (!result.IsSuccess)
        {
            return OperationResult<IReadOnlyList<RunningEditor>>.Failure(result.Error);
        }

        List<RunningEditor> editors = (result.Value.Items ?? [])
            .Select(dto => dto.MapToRunningEditor())
            .ToList();
        return OperationResult<IReadOnlyList<RunningEditor>>.Success(editors);
    }
}
