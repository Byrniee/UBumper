namespace UBumper.UnityCli.Process;

/// <summary>
/// Finds the <c>unity</c> CLI executable.
/// </summary>
internal interface IUnityExecutableLocator
{
    /// <summary>
    /// Finds the <c>unity</c> executable: on the PATH first, then in the per-OS install locations.
    /// </summary>
    /// <returns>The full path, or <see langword="null"/> when it is not installed.</returns>
    string? Locate();
}
