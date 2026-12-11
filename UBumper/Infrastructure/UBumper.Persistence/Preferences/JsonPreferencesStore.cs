using Microsoft.Extensions.Logging;
using UBumper.Domain.Preferences;
using UBumper.Domain.Results;
using UBumper.Persistence.Files;
using UBumper.Persistence.Json;
using UBumper.Persistence.Mapping;

namespace UBumper.Persistence.Preferences;

/// <summary>
/// Keeps the user's settings in <c>preferences.json</c> in the app-data folder.
/// </summary>
internal sealed class JsonPreferencesStore : IPreferencesStore
{
    /// <summary>
    /// The file name.
    /// </summary>
    internal const string FileName = "preferences.json";

    private readonly JsonFileStore<UserPreferencesDocument> _file;

    /// <summary>
    /// Initializes a new instance of the <see cref="JsonPreferencesStore"/> class.
    /// </summary>
    /// <param name="directory">The folder to keep the file in.</param>
    /// <param name="logger">Logs files that cannot be read or written.</param>
    public JsonPreferencesStore(IAppDataDirectory directory, ILogger<JsonPreferencesStore> logger)
    {
        _file = new JsonFileStore<UserPreferencesDocument>(
            Path.Combine(directory.Path, FileName),
            PersistenceJsonContext.Default.UserPreferencesDocument,
            logger);
    }

    /// <inheritdoc />
    public async Task<OperationResult<UserPreferences>> LoadAsync(CancellationToken cancellationToken)
    {
        OperationResult<UserPreferencesDocument> document = await _file.ReadAsync(cancellationToken).ConfigureAwait(false);
        return document.IsSuccess
            ? OperationResult<UserPreferences>.Success(document.Value.MapToUserPreferences())
            : OperationResult<UserPreferences>.Failure(document.Error);
    }

    /// <inheritdoc />
    public Task<OperationResult> SaveAsync(UserPreferences preferences, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(preferences);
        return _file.WriteAsync(preferences.MapToUserPreferencesDocument(), cancellationToken);
    }
}
