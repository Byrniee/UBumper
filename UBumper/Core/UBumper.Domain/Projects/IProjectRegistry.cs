using UBumper.Domain.Editors;
using UBumper.Domain.Results;

namespace UBumper.Domain.Projects;

/// <summary>
/// Reads the projects registered in Unity Hub and the editors running now.
/// </summary>
public interface IProjectRegistry
{
    /// <summary>
    /// Lists every project registered in Unity Hub. Projects whose editor version cannot be read are left out.
    /// </summary>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>The registered projects, or the failure.</returns>
    Task<OperationResult<IReadOnlyList<UnityProject>>> GetProjectsAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Lists the Unity editors running now.
    /// </summary>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>The running editors, or the failure.</returns>
    Task<OperationResult<IReadOnlyList<RunningEditor>>> GetRunningEditorsAsync(CancellationToken cancellationToken);
}
