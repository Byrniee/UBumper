using System.ComponentModel;
using System.Diagnostics;
using Microsoft.Extensions.Logging;
using UBumper.Abstractions.Platform;

namespace UBumper.Platform.Shell;

/// <summary>
/// Opens folders in the file manager: Explorer on Windows, Finder (<c>open</c>) on macOS and <c>xdg-open</c> on
/// Linux.
/// </summary>
internal sealed class SystemFolderLauncher : IFolderLauncher
{
    private readonly ILogger<SystemFolderLauncher> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="SystemFolderLauncher"/> class.
    /// </summary>
    /// <param name="logger">The logger.</param>
    public SystemFolderLauncher(ILogger<SystemFolderLauncher> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public bool Open(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !Path.IsPathFullyQualified(path))
        {
            _logger.LogWarning("Refused to open {Path}: only full folder paths are opened", path);
            return false;
        }

        try
        {
            Directory.CreateDirectory(path);
            using Process? process = Process.Start(CreateStartInfo(path));
            return true;
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException or IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "Could not open {Path}", path);
            return false;
        }
    }

    /// <summary>
    /// Builds the command that opens a folder on the current operating system.
    /// </summary>
    /// <param name="path">The folder's full path.</param>
    /// <returns>The process to start.</returns>
    internal static ProcessStartInfo CreateStartInfo(string path)
    {
        string program = OperatingSystem.IsWindows() ? "explorer.exe" : OperatingSystem.IsMacOS() ? "open" : "xdg-open";
        ProcessStartInfo startInfo = new(program) { UseShellExecute = false };
        startInfo.ArgumentList.Add(path);
        return startInfo;
    }
}
