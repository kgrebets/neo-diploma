namespace BuyKo.Services.Search;

/// <summary>Search box suggestions: matching categories first, then products.</summary>
public sealed record SuggestionsDto(
    IReadOnlyList<CategorySuggestionDto> Categories,
    IReadOnlyList<ProductSuggestionDto> Products);

public sealed record CategorySuggestionDto(int Id, string Slug, string Name);

/// <param name="MinPrice">Lowest in-stock price; null when no store has it in stock.</param>
public sealed record ProductSuggestionDto(int Id, string Name, string Brand, string ImageUrl, decimal? MinPrice);
