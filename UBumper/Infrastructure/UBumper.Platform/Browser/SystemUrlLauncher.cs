using System.ComponentModel;
using System.Diagnostics;
using Microsoft.Extensions.Logging;
using UBumper.Abstractions.Platform;

namespace UBumper.Platform.Browser;

/// <summary>
/// Opens web pages in the default browser: through the shell on Windows, with <c>open</c> on macOS and with
/// <c>xdg-open</c> on Linux.
/// </summary>
internal sealed class SystemUrlLauncher : IUrlLauncher
{
    private readonly ILogger<SystemUrlLauncher> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="SystemUrlLauncher"/> class.
    /// </summary>
    /// <param name="logger">The logger.</param>
    public SystemUrlLauncher(ILogger<SystemUrlLauncher> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public bool Open(Uri address)
    {
        ArgumentNullException.ThrowIfNull(address);
        if (!IsWebAddress(address))
        {
            _logger.LogWarning("Refused to open {Address}: only http and https pages are opened", address);
            return false;
        }

        try
        {
            using System.Diagnostics.Process? process = System.Diagnostics.Process.Start(CreateStartInfo(address));
            return true;
        }
        catch (Win32Exception exception)
        {
            _logger.LogWarning(exception, "Could not open {Address}", address);
            return false;
        }
        catch (InvalidOperationException exception)
        {
            _logger.LogWarning(exception, "Could not open {Address}", address);
            return false;
        }
    }

    /// <summary>
    /// Whether an address is an absolute <c>http</c> or <c>https</c> address.
    /// </summary>
    /// <param name="address">The address.</param>
    /// <returns><see langword="true"/> when it may be opened.</returns>
    internal static bool IsWebAddress(Uri address)
    {
        return address.IsAbsoluteUri && (address.Scheme == Uri.UriSchemeHttps || address.Scheme == Uri.UriSchemeHttp);
    }

    /// <summary>
    /// Builds the command that opens an address on the current operating system.
    /// </summary>
    /// <param name="address">The address.</param>
    /// <returns>The process to start.</returns>
    internal static ProcessStartInfo CreateStartInfo(Uri address)
    {
        if (OperatingSystem.IsWindows())
        {
            return new ProcessStartInfo(address.AbsoluteUri) { UseShellExecute = true };
        }

        ProcessStartInfo startInfo = new(OperatingSystem.IsMacOS() ? "open" : "xdg-open") { UseShellExecute = false };
        startInfo.ArgumentList.Add(address.AbsoluteUri);
        return startInfo;
    }
}
