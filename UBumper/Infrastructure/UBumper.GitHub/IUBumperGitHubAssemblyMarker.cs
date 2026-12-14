using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("UBumper.GitHub.Tests")]

namespace UBumper.GitHub;

/// <summary>
/// Marks the UBumper.GitHub assembly and holds its <see cref="InternalsVisibleToAttribute"/> entries: the tests
/// run the internal release source against a fake HTTP handler.
/// </summary>
internal interface IUBumperGitHubAssemblyMarker
{
}
