using UBumper.Domain.Results;
using UBumper.Domain.Startup;

namespace UBumper.Platform.Startup;

/// <summary>
/// A start-at-login entry kept as a file whose whole content is generated: the macOS LaunchAgent and the Linux
/// autostart file. A file that differs from what would be written, because it starts another executable or was
/// changed by hand, is <see cref="StartAtLoginEntryState.Stale"/>.
/// </summary>
internal abstract class FileStartAtLoginEntry : IStartAtLoginEntry
{
    /// <summary>
    /// Initializes a new instance of the <see cref="FileStartAtLoginEntry"/> class.
    /// </summary>
    /// <param name="options">The folders and the executable.</param>
    protected FileStartAtLoginEntry(StartAtLoginOptions options)
    {
        Options = options;
    }

    /// <summary>
    /// Gets the full path of the entry's file.
    /// </summary>
    public abstract string FilePath { get; }

    /// <summary>
    /// Gets the folders and the executable.
    /// </summary>
    protected StartAtLoginOptions Options { get; }

    /// <inheritdoc />
    public async Task<OperationResult<StartAtLoginEntryState>> GetStateAsync(CancellationToken cancellationToken)
    {
        try
        {
            if (!File.Exists(FilePath))
            {
                return OperationResult<StartAtLoginEntryState>.Success(StartAtLoginEntryState.None);
            }

            OperationResult<string> executable = Options.GetExecutablePath();
            if (!executable.IsSuccess)
            {
                return OperationResult<StartAtLoginEntryState>.Success(StartAtLoginEntryState.Stale);
            }

            string content = await File.ReadAllTextAsync(FilePath, cancellationToken).ConfigureAwait(false);
            bool isCurrent = string.Equals(content.ReplaceLineEndings("\n"), BuildContent(executable.Value), StringComparison.Ordinal);
            return OperationResult<StartAtLoginEntryState>.Success(isCurrent ? StartAtLoginEntryState.Current : StartAtLoginEntryState.Stale);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return OperationResult<StartAtLoginEntryState>.Failure(ErrorKind.Failed, exception.Message);
        }
    }

    /// <inheritdoc />
    public async Task<OperationResult> WriteAsync(CancellationToken cancellationToken)
    {
        OperationResult<string> executable = Options.GetExecutablePath();
        if (!executable.IsSuccess)
        {
            return OperationResult.Failure(executable.Error);
        }

        string temporaryPath = FilePath + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            await File.WriteAllTextAsync(temporaryPath, BuildContent(executable.Value), cancellationToken).ConfigureAwait(false);
            File.Move(temporaryPath, FilePath, overwrite: true);
            return OperationResult.Success();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            TryDelete(temporaryPath);
            return OperationResult.Failure(ErrorKind.Failed, exception.Message);
        }
    }

    /// <inheritdoc />
    public Task<OperationResult> RemoveAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            File.Delete(FilePath);
            return Task.FromResult(OperationResult.Success());
        }
        catch (DirectoryNotFoundException)
        {
            return Task.FromResult(OperationResult.Success());
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return Task.FromResult(OperationResult.Failure(ErrorKind.Failed, exception.Message));
        }
    }

    /// <summary>
    /// Builds the file's content, with <c>\n</c> line endings.
    /// </summary>
    /// <param name="executablePath">The executable's full path.</param>
    /// <returns>The content.</returns>
    internal abstract string BuildContent(string executablePath);

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Best effort: a leftover temporary file does no harm and is replaced next time.
        }
    }
}
