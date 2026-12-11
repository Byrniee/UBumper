using Microsoft.Extensions.Logging;
using UBumper.Domain.Results;
using UBumper.Domain.Updates;
using UBumper.Persistence.Files;
using UBumper.Persistence.Json;
using UBumper.Persistence.Mapping;

namespace UBumper.Persistence.Updates;

/// <summary>
/// Keeps the skipped, snoozed and announced versions in <c>update-state.json</c> in the app-data folder.
/// </summary>
internal sealed class JsonUpdateStateStore : IUpdateStateStore
{
    /// <summary>
    /// The file name.
    /// </summary>
    internal const string FileName = "update-state.json";

    private readonly JsonFileStore<UpdateStateDocument> _file;

    /// <summary>
    /// Initializes a new instance of the <see cref="JsonUpdateStateStore"/> class.
    /// </summary>
    /// <param name="directory">The folder to keep the file in.</param>
    /// <param name="logger">Logs files that cannot be read or written.</param>
    public JsonUpdateStateStore(IAppDataDirectory directory, ILogger<JsonUpdateStateStore> logger)
    {
        _file = new JsonFileStore<UpdateStateDocument>(
            Path.Combine(directory.Path, FileName),
            PersistenceJsonContext.Default.UpdateStateDocument,
            logger);
    }

    /// <inheritdoc />
    public async Task<OperationResult<UpdateState>> LoadAsync(CancellationToken cancellationToken)
    {
        OperationResult<UpdateStateDocument> document = await _file.ReadAsync(cancellationToken).ConfigureAwait(false);
        return document.IsSuccess
            ? OperationResult<UpdateState>.Success(document.Value.MapToUpdateState())
            : OperationResult<UpdateState>.Failure(document.Error);
    }

    /// <inheritdoc />
    public Task<OperationResult> SaveAsync(UpdateState state, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(state);
        return _file.WriteAsync(state.MapToUpdateStateDocument(), cancellationToken);
    }
}
