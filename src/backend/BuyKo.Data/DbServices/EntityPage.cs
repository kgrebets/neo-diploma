namespace BuyKo.Data.DbServices;

/// <summary>One page of query results plus the total number of matches.</summary>
public sealed record EntityPage<T>(IReadOnlyList<T> Items, int TotalCount);
