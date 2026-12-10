namespace UBumper.Domain.Releases;

/// <summary>
/// Which page of the release list to fetch.
/// </summary>
/// <param name="Limit">The most releases to return.</param>
/// <param name="Offset">How many releases to skip, for paging.</param>
/// <param name="FromYear">When set, only releases from this year onwards.</param>
public sealed record ReleaseQuery(int Limit = 20, int Offset = 0, int? FromYear = null);
