using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("UBumper.Desktop.Tests")]
[assembly: InternalsVisibleTo("DynamicProxyGenAssembly2")]

namespace UBumper.Desktop;

/// <summary>
/// Marks the UBumper.Desktop assembly and holds its <see cref="InternalsVisibleToAttribute"/> entries: the tests
/// drive the internal view models and Moq mocks the internal services.
/// </summary>
internal interface IUBumperDesktopAssemblyMarker
{
}
