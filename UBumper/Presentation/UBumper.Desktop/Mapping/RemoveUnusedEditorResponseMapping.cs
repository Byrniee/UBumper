using UBumper.Abstractions.Editors.RemoveUnusedEditor;

namespace UBumper.Desktop.Mapping;

/// <summary>
/// Maps <see cref="RemoveUnusedEditorResponse"/> to its line in the summary.
/// </summary>
internal static class RemoveUnusedEditorResponseMapping
{
    /// <summary>
    /// How many project names are listed before <c>+N more</c>.
    /// </summary>
    internal const int ProjectNamesShown = 3;

    /// <summary>
    /// Maps a removal result to a sentence saying whether the old editor was removed and, if not, why.
    /// </summary>
    /// <param name="response">The removal result.</param>
    /// <returns>The sentence.</returns>
    public static string MapToSummaryText(this RemoveUnusedEditorResponse response)
    {
        ArgumentNullException.ThrowIfNull(response);

        string version = $"Unity {response.Version}";
        if (response.Removed)
        {
            return $"Removed {version}.";
        }

        return response.KeptReason switch
        {
            EditorKeptReason.SettingOff => $"Kept {version}: removing old editors is turned off in the settings.",
            EditorKeptReason.IsTarget => $"Kept {version}: it is the new version.",
            EditorKeptReason.NotInstalled => $"{version} is not installed, so there was nothing to remove.",
            EditorKeptReason.IsDefaultEditor => $"Kept {version}: it is your default Unity editor.",
            EditorKeptReason.InUseByRunningEditor => $"Kept {version}: a running Unity editor is using it.",
            EditorKeptReason.UsedByProjects => $"Kept {version}: still used by {Names(response.UsedBy)}.",
            EditorKeptReason.UninstallFailed => $"Could not remove {version}: {response.Detail}",
            _ => $"Kept {version}: {response.Detail ?? "whether it is still needed could not be checked."}",
        };
    }

    private static string Names(IReadOnlyList<string> names)
    {
        List<string> shown = names.Take(ProjectNamesShown).ToList();
        if (names.Count > ProjectNamesShown)
        {
            shown.Add($"{names.Count - ProjectNamesShown} more");
        }

        return string.Join(", ", shown);
    }
}
