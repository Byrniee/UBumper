namespace UBumper.Abstractions.Platform;

/// <summary>
/// Opens web pages in the user's default browser.
/// </summary>
public interface IUrlLauncher
{
    /// <summary>
    /// Opens a web page.
    /// </summary>
    /// <param name="address">The page's address; only <c>http</c> and <c>https</c> are opened.</param>
    /// <returns><see langword="true"/> when the browser was started.</returns>
    bool Open(Uri address);
}
