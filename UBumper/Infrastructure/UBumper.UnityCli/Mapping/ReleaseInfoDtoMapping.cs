using System.Globalization;
using UBumper.Domain.Releases;
using UBumper.Domain.Versions;
using UBumper.UnityCli.Json;

namespace UBumper.UnityCli.Mapping;

/// <summary>
/// Maps <see cref="ReleaseInfoDto"/> to <see cref="ReleaseInfo"/>.
/// </summary>
internal static class ReleaseInfoDtoMapping
{
    /// <summary>
    /// Maps the release details.
    /// </summary>
    /// <param name="dto">The details.</param>
    /// <returns>The release, or <see langword="null"/> when its version or changeset is missing.</returns>
    public static ReleaseInfo? MapToReleaseInfo(this ReleaseInfoDto dto)
    {
        if (!EditorVersion.TryParse(dto.Version, out EditorVersion? version) || string.IsNullOrWhiteSpace(dto.Changeset))
        {
            return null;
        }

        DateTimeOffset? releaseDate = DateTimeOffset.TryParse(dto.ReleaseDate, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTimeOffset date)
            ? date
            : null;
        Uri? notesUrl = Uri.TryCreate(dto.ReleaseNotesUrl, UriKind.Absolute, out Uri? uri) ? uri : null;

        return new ReleaseInfo(version, dto.Changeset, dto.Stream ?? string.Empty, releaseDate, notesUrl);
    }
}
