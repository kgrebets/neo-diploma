namespace BuyKo.Services.Common;

/// <summary>Standard list envelope: one page of items plus paging info (see docs/api.md).</summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int Limit, int TotalCount);
