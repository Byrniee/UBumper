using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("UBumper.Application.Tests")]
[assembly: InternalsVisibleTo("DynamicProxyGenAssembly2")]

namespace UBumper.Application;

/// <summary>
/// Marks the UBumper.Application assembly and holds its <see cref="InternalsVisibleToAttribute"/> entries:
/// the tests construct the internal handlers and Moq mocks the internal services.
/// </summary>
internal interface IUBumperApplicationAssemblyMarker
{
}
