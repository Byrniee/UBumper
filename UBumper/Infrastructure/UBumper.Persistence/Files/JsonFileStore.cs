using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Microsoft.Extensions.Logging;
using UBumper.Domain.Results;

namespace UBumper.Persistence.Files;

/// <summary>
/// Reads and writes one JSON document in one file. Writes go to a temporary file first, which then replaces the
/// file, so a crash mid-write never leaves a half-written file. A file that cannot be parsed is moved aside to
/// <c>.bak</c> and treated as missing. Reads and writes through one instance never overlap.
/// </summary>
/// <typeparam name="TDocument">The document type; a new instance stands for "nothing saved".</typeparam>
internal sealed class JsonFileStore<TDocument>
    where TDocument : class, new()
{
    private readonly JsonTypeInfo<TDocument> _typeInfo;
    private readonly ILogger _logger;
    private readonly SemaphoreSlim _gate = new(1, 1);

    /// <summary>
    /// Initializes a new instance of the <see cref="JsonFileStore{TDocument}"/> class.
    /// </summary>
    /// <param name="filePath">The full path of the file.</param>
    /// <param name="typeInfo">The source-generated JSON metadata of the document.</param>
    /// <param name="logger">Logs files that cannot be read or written.</param>
    public JsonFileStore(string filePath, JsonTypeInfo<TDocument> typeInfo, ILogger logger)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        FilePath = filePath;
        _typeInfo = typeInfo;
        _logger = logger;
    }

    /// <summary>
    /// Gets the full path of the file.
    /// </summary>
    public string FilePath { get; }

    /// <summary>
    /// Gets the path an unreadable file is moved to.
    /// </summary>
    public string BackupPath => FilePath + ".bak";

    /// <summary>
    /// Gets the path written to before it replaces the file.
    /// </summary>
    public string TempPath => FilePath + ".tmp";

    /// <summary>
    /// Reads the document.
    /// </summary>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>The document; a new, empty one when the file is missing or cannot be parsed; or the failure when
    /// the file exists but cannot be opened.</returns>
    public async Task<OperationResult<TDocument>> ReadAsync(CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (!File.Exists(FilePath))
            {
                return OperationResult<TDocument>.Success(new TDocument());
            }

            TDocument? document = null;
            JsonException? parseError = null;
            FileStream stream = new(FilePath, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, FileOptions.Asynchronous);
            await using (stream.ConfigureAwait(false))
            {
                try
                {
                    document = await JsonSerializer.DeserializeAsync(stream, _typeInfo, cancellationToken).ConfigureAwait(false);
                }
                catch (JsonException exception)
                {
                    parseError = exception;
                }
            }

            if (document is null)
            {
                KeepUnreadableFile(parseError);
                return OperationResult<TDocument>.Success(new TDocument());
            }

            return OperationResult<TDocument>.Success(document);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "Could not read {Path}", FilePath);
            return OperationResult<TDocument>.Failure(ErrorKind.Failed, $"Could not read {FilePath}: {exception.Message}");
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>
    /// Writes the document, replacing the file only once the new content is fully on disk.
    /// </summary>
    /// <param name="document">The document to write.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>Success, or the failure; on failure the file is unchanged.</returns>
    public async Task<OperationResult> WriteAsync(TDocument document, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(document);

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        bool replaced = false;
        try
        {
            string? folder = Path.GetDirectoryName(FilePath);
            if (!string.IsNullOrEmpty(folder))
            {
                Directory.CreateDirectory(folder);
            }

            FileStream stream = new(TempPath, FileMode.Create, FileAccess.Write, FileShare.None, 4096, FileOptions.Asynchronous);
            await using (stream.ConfigureAwait(false))
            {
                await JsonSerializer.SerializeAsync(stream, document, _typeInfo, cancellationToken).ConfigureAwait(false);
                await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
                stream.Flush(flushToDisk: true);
            }

            File.Move(TempPath, FilePath, overwrite: true);
            replaced = true;
            return OperationResult.Success();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "Could not save {Path}", FilePath);
            return OperationResult.Failure(ErrorKind.Failed, $"Could not save {FilePath}: {exception.Message}");
        }
        finally
        {
            if (!replaced)
            {
                DeleteTempFile();
            }

            _gate.Release();
        }
    }

    private void KeepUnreadableFile(JsonException? parseError)
    {
        try
        {
            File.Move(FilePath, BackupPath, overwrite: true);
            _logger.LogWarning(parseError, "{Path} could not be read; it was moved to {BackupPath} and the defaults are used", FilePath, BackupPath);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "{Path} could not be read, nor moved to {BackupPath}; the defaults are used", FilePath, BackupPath);
        }
    }

    private void DeleteTempFile()
    {
        try
        {
            if (File.Exists(TempPath))
            {
                File.Delete(TempPath);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogDebug(exception, "Could not delete {Path}", TempPath);
        }
    }
}
