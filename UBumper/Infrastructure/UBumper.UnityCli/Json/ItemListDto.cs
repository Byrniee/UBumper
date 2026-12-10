namespace UBumper.UnityCli.Json;

/// <summary>
/// The <c>data</c> of a listing command: rows in <c>items</c>, plus paging fields.
/// </summary>
/// <typeparam name="TItem">The row type.</typeparam>
internal sealed class ItemListDto<TItem>
{
    /// <summary>
    /// Gets the rows.
    /// </summary>
    public IReadOnlyList<TItem>? Items { get; init; }

    /// <summary>
    /// Gets the full count, or <see langword="null"/> when the service does not report one.
    /// </summary>
    public int? Total { get; init; }

    /// <summary>
    /// Gets the offset of the next page, or <see langword="null"/> on the last page.
    /// </summary>
    public int? NextPage { get; init; }
}
