using UBumper.Domain.Preferences;
using UBumper.Domain.Versions;

namespace UBumper.Abstractions.Projects.UpgradeProjects;

/// <summary>
/// The state of one project in an upgrade run: reported as progress while it runs, and in the final response.
/// </summary>
/// <param name="Index">The project's position in the request.</param>
/// <param name="Path">The full path of the project folder.</param>
/// <param name="Title">The project's display name.</param>
/// <param name="Mode">How it is moved.</param>
/// <param name="Status">Where it is.</param>
/// <param name="PreviousVersion">The version its <c>ProjectVersion.txt</c> recorded before the move, once read.</param>
/// <param name="Reason">Why it was skipped or failed, or <see langword="null"/>.</param>
public sealed record ProjectUpgradeOutcome(
    int Index,
    string Path,
    string Title,
    UpgradeMode Mode,
    ProjectUpgradeStatus Status,
    EditorVersion? PreviousVersion,
    string? Reason);
