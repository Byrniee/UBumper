using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("UBumper.Scheduling.Tests")]

namespace UBumper.Scheduling;

/// <summary>
/// Marks the UBumper.Scheduling assembly and holds its <see cref="InternalsVisibleToAttribute"/> entries: the
/// tests drive the internal scheduler directly.
/// </summary>
internal interface IUBumperSchedulingAssemblyMarker
{
}
