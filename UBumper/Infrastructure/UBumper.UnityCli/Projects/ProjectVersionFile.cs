using System.Text;
using UBumper.Domain.Projects;
using UBumper.Domain.Results;
using UBumper.Domain.Versions;

namespace UBumper.UnityCli.Projects;

/// <summary>
/// Reads and writes <c>ProjectSettings/ProjectVersion.txt</c>. A write changes only the
/// <c>m_EditorVersion</c> and <c>m_EditorVersionWithRevision</c> lines, keeps every other line, the line
/// endings and any byte-order mark, and replaces the file in one move so a failure never leaves it half written.
/// </summary>
internal sealed class ProjectVersionFile : IProjectVersionFile
{
    private const string VersionKey = "m_EditorVersion:";
    private const string RevisionKey = "m_EditorVersionWithRevision:";

    private static readonly byte[] Utf8Bom = [0xEF, 0xBB, 0xBF];

    /// <inheritdoc />
    public async Task<OperationResult<ProjectVersion>> ReadAsync(string projectPath, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(projectPath);

        string path = GetPath(projectPath);
        if (!File.Exists(path))
        {
            return OperationResult<ProjectVersion>.Failure(ErrorKind.NotFound, $"{path} does not exist.");
        }

        string text;
        try
        {
            text = await File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return OperationResult<ProjectVersion>.Failure(ErrorKind.Failed, $"{path} could not be read: {exception.Message}");
        }

        EditorVersion? version = null;
        string? changeset = null;
        foreach (string rawLine in text.Split('\n'))
        {
            string line = rawLine.TrimEnd('\r');
            if (line.StartsWith(RevisionKey, StringComparison.Ordinal))
            {
                changeset = ParseChangeset(line[RevisionKey.Length..]);
            }
            else if (line.StartsWith(VersionKey, StringComparison.Ordinal))
            {
                EditorVersion.TryParse(line[VersionKey.Length..], out version);
            }
        }

        return version is null
            ? OperationResult<ProjectVersion>.Failure(ErrorKind.InvalidOutput, $"{path} has no readable m_EditorVersion line.")
            : OperationResult<ProjectVersion>.Success(new ProjectVersion(version, changeset));
    }

    /// <inheritdoc />
    public async Task<OperationResult> WriteAsync(string projectPath, EditorVersion version, string changeset, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(projectPath);
        ArgumentNullException.ThrowIfNull(version);

        if (string.IsNullOrWhiteSpace(changeset) || !changeset.All(char.IsAsciiLetterOrDigit))
        {
            return OperationResult.Failure(ErrorKind.InvalidRequest, $"'{changeset}' is not a changeset.");
        }

        string path = GetPath(projectPath);
        if (!File.Exists(path))
        {
            return OperationResult.Failure(ErrorKind.NotFound, $"{path} does not exist.");
        }

        try
        {
            byte[] bytes = await File.ReadAllBytesAsync(path, cancellationToken).ConfigureAwait(false);
            bool hasBom = bytes.AsSpan().StartsWith(Utf8Bom);
            string text = Encoding.UTF8.GetString(hasBom ? bytes[Utf8Bom.Length..] : bytes);

            string? updated = Rewrite(text, version, changeset);
            if (updated is null)
            {
                return OperationResult.Failure(ErrorKind.InvalidOutput, $"{path} has no m_EditorVersion line.");
            }

            string temporaryPath = path + ".ubumper-tmp";
            await File.WriteAllTextAsync(temporaryPath, updated, new UTF8Encoding(hasBom), cancellationToken).ConfigureAwait(false);
            File.Move(temporaryPath, path, overwrite: true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return OperationResult.Failure(ErrorKind.Failed, $"{path} could not be written: {exception.Message}");
        }

        return OperationResult.Success();
    }

    /// <summary>
    /// Replaces the version lines in the file's text.
    /// </summary>
    /// <param name="text">The current text.</param>
    /// <param name="version">The new version.</param>
    /// <param name="changeset">The new changeset.</param>
    /// <returns>The new text, or <see langword="null"/> when the text has no <c>m_EditorVersion</c> line.</returns>
    internal static string? Rewrite(string text, EditorVersion version, string changeset)
    {
        string newline = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        List<string> lines = [.. text.Split('\n')];
        int versionLine = -1;
        bool hasRevisionLine = false;

        for (int i = 0; i < lines.Count; i++)
        {
            string line = lines[i];
            string carriageReturn = line.EndsWith('\r') ? "\r" : string.Empty;
            if (line.StartsWith(RevisionKey, StringComparison.Ordinal))
            {
                lines[i] = $"{RevisionKey} {version} ({changeset}){carriageReturn}";
                hasRevisionLine = true;
            }
            else if (line.StartsWith(VersionKey, StringComparison.Ordinal))
            {
                lines[i] = $"{VersionKey} {version}{carriageReturn}";
                versionLine = i;
            }
        }

        if (versionLine < 0)
        {
            return null;
        }

        if (!hasRevisionLine)
        {
            string carriageReturn = newline == "\r\n" ? "\r" : string.Empty;
            string revisionLine = $"{RevisionKey} {version} ({changeset})";
            if (versionLine == lines.Count - 1)
            {
                // The version line is the last line and has no newline after it.
                lines[versionLine] += newline.TrimEnd('\n');
                lines.Add(revisionLine);
            }
            else
            {
                lines.Insert(versionLine + 1, revisionLine + carriageReturn);
            }
        }

        return string.Join('\n', lines);
    }

    private static string GetPath(string projectPath)
    {
        return Path.Combine(projectPath, "ProjectSettings", "ProjectVersion.txt");
    }

    private static string? ParseChangeset(string value)
    {
        int open = value.IndexOf('(', StringComparison.Ordinal);
        int close = value.LastIndexOf(')');
        if (open < 0 || close <= open + 1)
        {
            return null;
        }

        return value[(open + 1)..close].Trim();
    }
}
