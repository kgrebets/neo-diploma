using BuyKo.Data.DbServices;

namespace BuyKo.Services.Categories;

internal sealed class CategoryService(ICategoryDbService categoryDb, IProductDbService productDb) : ICategoryService
{
    public async Task<IReadOnlyList<CategoryDto>> GetAllAsync(CancellationToken ct = default)
    {
        var categories = await categoryDb.GetAllAsync(ct);
        var productCounts = await productDb.CountByCategoryAsync(ct);

        return categories
            .Select(c => new CategoryDto(c.Id, c.Slug, c.Name, c.ImageUrl, productCounts.GetValueOrDefault(c.Id)))
            .ToList();
    }
}
