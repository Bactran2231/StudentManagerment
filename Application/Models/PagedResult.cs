namespace StudentManagement.Application.Models;

public sealed class PagedResult<T>
{
    public IReadOnlyList<T> Items { get; init; } = [];
    public int TotalCount { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;
    public int TotalPages => PageSize <= 0 ? 1 : Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
    public bool HasPrevious => Page > 1;
    public bool HasNext => Page < TotalPages;
    public string? Search { get; init; }

    public static PagedResult<T> Create(IEnumerable<T> source, int page, int pageSize, string? search = null)
    {
        var list = source as IReadOnlyList<T> ?? source.ToList();
        var normalizedSize = Math.Clamp(pageSize, 1, 100);
        var totalPages = Math.Max(1, (int)Math.Ceiling(list.Count / (double)normalizedSize));
        var normalizedPage = Math.Clamp(page, 1, totalPages);

        return new PagedResult<T>
        {
            Items = list.Skip((normalizedPage - 1) * normalizedSize).Take(normalizedSize).ToList(),
            TotalCount = list.Count,
            Page = normalizedPage,
            PageSize = normalizedSize,
            Search = search
        };
    }
}
