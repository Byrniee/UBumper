using System.Globalization;
using UBumper.Domain.Editors;
using UBumper.Domain.Releases;
using UBumper.Domain.Results;
using UBumper.Domain.Versions;
using UBumper.UnityCli.Json;
using UBumper.UnityCli.Mapping;
using UBumper.UnityCli.Process;

namespace UBumper.UnityCli.Editors;

/// <summary>
/// Reads installed editors and releases through the <c>unity</c> CLI.
/// </summary>
internal sealed class UnityEditorCatalog : IEditorCatalog
{
    private readonly UnityCliClient _client;

    /// <summary>
    /// Initializes a new instance of the <see cref="UnityEditorCatalog"/> class.
    /// </summary>
    /// <param name="client">Runs CLI commands.</param>
    public UnityEditorCatalog(UnityCliClient client)
    {
        _client = client;
    }

    /// <inheritdoc />
    public async Task<OperationResult<IReadOnlyList<InstalledEditor>>> GetInstalledEditorsAsync(CancellationToken cancellationToken)
    {
        OperationResult<ItemListDto<InstalledEditorDto>> result = await _client.ExecuteAsync(
            ["editors", "--installed"],
            UnityCliJsonContext.Default.CliEnvelopeDtoItemListDtoInstalledEditorDto,
            CliTimeouts.Query,
            cancellationToken).ConfigureAwait(false);
        if (!result.IsSuccess)
        {
            return OperationResult<IReadOnlyList<InstalledEditor>>.Failure(result.Error);
        }

        List<InstalledEditor> editors = (result.Value.Items ?? [])
            .Select(dto => dto.MapToInstalledEditor())
            .OfType<InstalledEditor>()
            .ToList();
        return OperationResult<IReadOnlyList<InstalledEditor>>.Success(editors);
    }

    /// <inheritdoc />
    public async Task<OperationResult<IReadOnlyList<PatchUpgrade>>> GetAvailableUpgradesAsync(CancellationToken cancellationToken)
    {
        OperationResult<IReadOnlyList<EditorUpgradeDto>> result = await _client.ExecuteAsync(
            ["editors", "upgrade", "--all", "--dry-run"],
            UnityCliJsonContext.Default.CliEnvelopeDtoIReadOnlyListEditorUpgradeDto,
            CliTimeouts.Query,
            cancellationToken).ConfigureAwait(false);
        if (!result.IsSuccess)
        {
            return OperationResult<IReadOnlyList<PatchUpgrade>>.Failure(result.Error);
        }

        List<PatchUpgrade> upgrades = result.Value
            .Select(dto => dto.MapToPatchUpgrade())
            .OfType<PatchUpgrade>()
            .ToList();
        return OperationResult<IReadOnlyList<PatchUpgrade>>.Success(upgrades);
    }

    /// <inheritdoc />
    public async Task<OperationResult<ReleaseInfo>> GetReleaseInfoAsync(EditorVersion version, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(version);

        OperationResult<ReleaseInfoDto> result = await _client.ExecuteAsync(
            ["editors", "info", version.ToString()],
            UnityCliJsonContext.Default.CliEnvelopeDtoReleaseInfoDto,
            CliTimeouts.Query,
            cancellationToken).ConfigureAwait(false);
        if (!result.IsSuccess)
        {
            return OperationResult<ReleaseInfo>.Failure(result.Error);
        }

        ReleaseInfo? info = result.Value.MapToReleaseInfo();
        return info is null
            ? OperationResult<ReleaseInfo>.Failure(ErrorKind.InvalidOutput, $"The release details for {version} have no version or changeset.")
            : OperationResult<ReleaseInfo>.Success(info);
    }

    /// <inheritdoc />
    public async Task<OperationResult<ReleasePage>> GetReleasesAsync(ReleaseQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        List<string> arguments =
        [
            "releases",
            "--limit",
            query.Limit.ToString(CultureInfo.InvariantCulture),
            "--offset",
            query.Offset.ToString(CultureInfo.InvariantCulture),
        ];
        if (query.FromYear is int year)
        {
            arguments.Add("--from-year");
            arguments.Add(year.ToString(CultureInfo.InvariantCulture));
        }

        OperationResult<ItemListDto<ReleaseSummaryDto>> result = await _client.ExecuteAsync(
            arguments,
            UnityCliJsonContext.Default.CliEnvelopeDtoItemListDtoReleaseSummaryDto,
            CliTimeouts.Query,
            cancellationToken).ConfigureAwait(false);
        if (!result.IsSuccess)
        {
            return OperationResult<ReleasePage>.Failure(result.Error);
        }

        List<ReleaseSummary> releases = (result.Value.Items ?? [])
            .Select(dto => dto.MapToReleaseSummary())
            .OfType<ReleaseSummary>()
            .ToList();
        return OperationResult<ReleasePage>.Success(new ReleasePage(releases, result.Value.NextPage));
    }
}
