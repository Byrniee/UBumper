using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("UBumper.Platform.Tests")]

namespace UBumper.Platform;

/// <summary>
/// Marks the UBumper.Platform assembly and holds its <see cref="InternalsVisibleToAttribute"/> entries: the tests
/// build the internal start-at-login entries against temporary folders and a test registry key.
/// </summary>
internal interface IUBumperPlatformAssemblyMarker
{
}
