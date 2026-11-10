namespace BuyKo.Services.Categories;

public interface ICategoryService
{
    /// <summary>All categories in display order, with product counts.</summary>
    Task<IReadOnlyList<CategoryDto>> GetAllAsync(CancellationToken ct = default);
}
