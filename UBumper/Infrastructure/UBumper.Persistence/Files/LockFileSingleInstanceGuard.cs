using Microsoft.Extensions.Logging;
using UBumper.Abstractions.Platform;

namespace UBumper.Persistence.Files;

/// <summary>
/// Holds <see cref="FileName"/> in the app-data folder open with no sharing for as long as U-Bumper runs. A
/// second copy cannot open it and so knows to exit. On Windows the open itself is exclusive; on macOS and Linux
/// .NET takes an advisory <c>flock</c> lock, which all copies of U-Bumper respect. The operating system releases
/// the lock when the process ends, even after a crash, so a leftover file never blocks a later start.
/// </summary>
internal sealed class LockFileSingleInstanceGuard : ISingleInstanceGuard
{
    /// <summary>
    /// The lock file's name.
    /// </summary>
    internal const string FileName = "ubumper.lock";

    private readonly IAppDataDirectory _directory;
    private readonly ILogger<LockFileSingleInstanceGuard> _logger;
    private FileStream? _lock;

    /// <summary>
    /// Initializes a new instance of the <see cref="LockFileSingleInstanceGuard"/> class.
    /// </summary>
    /// <param name="directory">The folder the lock file lives in.</param>
    /// <param name="logger">The logger.</param>
    public LockFileSingleInstanceGuard(IAppDataDirectory directory, ILogger<LockFileSingleInstanceGuard> logger)
    {
        _directory = directory;
        _logger = logger;
    }

    /// <inheritdoc />
    public bool TryAcquire()
    {
        if (_lock is not null)
        {
            return true;
        }

        string path = Path.Combine(_directory.Path, FileName);
        try
        {
            Directory.CreateDirectory(_directory.Path);
            _lock = new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, bufferSize: 1, FileOptions.None);
            return true;
        }
        catch (IOException exception)
        {
            _logger.LogInformation(exception, "Another copy of U-Bumper holds {LockFile}", path);
            return false;
        }
        catch (UnauthorizedAccessException exception)
        {
            _logger.LogWarning(exception, "Could not open {LockFile}", path);
            return false;
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _lock?.Dispose();
        _lock = null;
    }
}
