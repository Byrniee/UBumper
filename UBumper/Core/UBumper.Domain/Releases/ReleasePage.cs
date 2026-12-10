namespace UBumper.Domain.Releases;

/// <summary>
/// One page of the release list.
/// </summary>
/// <param name="Items">The releases on this page.</param>
/// <param name="NextOffset">The offset of the next page, or <see langword="null"/> on the last page.</param>
public sealed record ReleasePage(IReadOnlyList<ReleaseSummary> Items, int? NextOffset);
