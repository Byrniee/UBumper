using UBumper.Domain.Projects;
using UBumper.Domain.Results;
using UBumper.Domain.Versions;

namespace UBumper.Abstractions.Updates.CheckForUpdates;

/// <summary>
/// Part of an update check that could not be completed.
/// </summary>
/// <param name="Line">The release line that could not be checked, or <see langword="null"/> when the minor-release
/// lookup failed.</param>
/// <param name="Projects">The projects affected; empty for the minor-release lookup.</param>
/// <param name="Error">Why it failed.</param>
public sealed record UpdateCheckProblem(ReleaseLine? Line, IReadOnlyList<UnityProject> Projects, OperationError Error);
