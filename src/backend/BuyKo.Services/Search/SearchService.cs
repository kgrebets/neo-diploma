using BuyKo.Data.DbServices;

namespace BuyKo.Services.Search;

internal sealed class SearchService(ICategoryDbService categoryDb, IProductDbService productDb) : ISearchService
{
    private static readonly SuggestionsDto Empty = new([], []);

    public async Task<SuggestionsDto> SuggestAsync(string text, int limit = ISearchService.DefaultLimit, CancellationToken ct = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(limit, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(limit, ISearchService.MaxLimit);

        var query = text.Trim();
        if (query.Length < ISearchService.MinQueryLength)
        {
            return Empty;
        }

        var categories = (await categoryDb.GetAllAsync(ct))
            .Where(c => c.Name.Contains(query, StringComparison.OrdinalIgnoreCase))
            .Take(ISearchService.MaxCategories)
            .Select(c => new CategorySuggestionDto(c.Id, c.Slug, c.Name))
            .ToList();

        var products = (await productDb.SuggestAsync(query, limit, ct))
            .Select(p => new ProductSuggestionDto(
                p.Id,
                p.Name,
                p.Brand.Name,
                p.ImageUrl ?? p.Category.ImageUrl,
                p.Offers.Where(o => o.InStock).Select(o => (decimal?)o.Price).Min()))
            .ToList();

        return new SuggestionsDto(categories, products);
    }
}
