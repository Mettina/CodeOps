namespace AddisEats.Api.Models.Dtos;

/// <summary>One page of results.</summary>
public record PagedResult<T>(IReadOnlyList<T> Data, int Page, int PageSize, int Total)
{
    /// <summary>The items on this page.</summary>
    /// <example>[]</example>
    public IReadOnlyList<T> Data { get; init; } = Data;

    /// <summary>Page number.</summary>
    /// <example>1</example>
    public int Page { get; init; } = Page;

    /// <summary>Items per page.</summary>
    /// <example>20</example>
    public int PageSize { get; init; } = PageSize;

    /// <summary>Items across all pages.</summary>
    /// <example>12</example>
    public int Total { get; init; } = Total;
}