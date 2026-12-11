using UBumper.Domain.Preferences;

namespace UBumper.Abstractions.Projects.UpgradeProjects;

/// <summary>
/// One project to move to the target editor, and how.
/// </summary>
/// <param name="Path">The full path of the project folder.</param>
/// <param name="Title">The project's display name.</param>
/// <param name="Mode">Quick (rewrite <c>ProjectVersion.txt</c>) or Full (open it headless in the target editor).</param>
public sealed record ProjectUpgradeItem(string Path, string Title, UpgradeMode Mode);
