namespace BuyKo.Services.Products;

/// <summary>Product list request: optional free-text query, optional category slug, paging.</summary>
public sealed record ProductQuery(
    string? Q,
    string? Category,
    int Page = ProductQuery.DefaultPage,
    int Limit = ProductQuery.DefaultLimit)
{
    public const int DefaultPage = 1;
    public const int MaxPage = 10_000;
    public const int DefaultLimit = 20;
    public const int MaxLimit = 50;
}
