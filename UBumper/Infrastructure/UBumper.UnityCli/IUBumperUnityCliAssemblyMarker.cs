using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("UBumper.UnityCli.Tests")]
[assembly: InternalsVisibleTo("DynamicProxyGenAssembly2")]

namespace UBumper.UnityCli;

/// <summary>
/// Marks the UBumper.UnityCli assembly and holds its <see cref="InternalsVisibleToAttribute"/> entries:
/// the tests reach the internal gateways and Moq mocks the internal <c>ICliRunner</c>.
/// </summary>
internal interface IUBumperUnityCliAssemblyMarker
{
}
