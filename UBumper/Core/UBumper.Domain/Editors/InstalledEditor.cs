using UBumper.Domain.Versions;

namespace UBumper.Domain.Editors;

/// <summary>
/// A Unity editor installed on this machine and known to Unity Hub.
/// </summary>
/// <param name="Version">The editor version.</param>
/// <param name="Architecture">The CPU architecture, such as <c>x86_64</c> or <c>arm64</c>.</param>
/// <param name="ExecutablePath">The full path of the editor executable.</param>
/// <param name="ModuleNames">The installed platform modules, such as <c>Windows</c> or <c>Web</c>.</param>
/// <param name="IsDefault">Whether this is the Unity CLI's default editor.</param>
public sealed record InstalledEditor(
    EditorVersion Version,
    string Architecture,
    string ExecutablePath,
    IReadOnlyList<string> ModuleNames,
    bool IsDefault);
