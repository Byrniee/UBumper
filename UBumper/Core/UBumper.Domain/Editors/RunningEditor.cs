using UBumper.Domain.Versions;

namespace UBumper.Domain.Editors;

/// <summary>
/// A Unity editor process that is running now, and the project it has open.
/// </summary>
/// <param name="ProcessId">The editor's process id.</param>
/// <param name="ProjectPath">The full path of the open project, when known.</param>
/// <param name="EditorVersion">The editor version, when known.</param>
public sealed record RunningEditor(int ProcessId, string? ProjectPath, EditorVersion? EditorVersion);
