namespace BuyKo.Services.Search;

public interface ISearchService
{
    public const int MinQueryLength = 3;
    public const int MaxQueryLength = 100;
    public const int DefaultLimit = 7;
    public const int MaxLimit = 10;
    public const int MaxCategories = 3;

    /// <summary>
    /// Suggestions for the search box: up to <see cref="MaxCategories"/> categories whose name contains the text
    /// and up to <paramref name="limit"/> products. Text shorter than <see cref="MinQueryLength"/> after trimming
    /// gives empty suggestions.
    /// </summary>
    Task<SuggestionsDto> SuggestAsync(string text, int limit = DefaultLimit, CancellationToken ct = default);
}
