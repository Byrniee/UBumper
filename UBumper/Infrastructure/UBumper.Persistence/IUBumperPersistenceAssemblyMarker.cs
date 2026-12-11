using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("UBumper.Persistence.Tests")]
[assembly: InternalsVisibleTo("DynamicProxyGenAssembly2")]

namespace UBumper.Persistence;

/// <summary>
/// Marks the UBumper.Persistence assembly and holds its <see cref="InternalsVisibleToAttribute"/> entries:
/// the tests construct the internal stores against a temporary folder, and Moq mocks their loggers.
/// </summary>
internal interface IUBumperPersistenceAssemblyMarker
{
}
