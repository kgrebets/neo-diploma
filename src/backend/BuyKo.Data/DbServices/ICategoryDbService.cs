using BuyKo.Data.Entities;

namespace BuyKo.Data.DbServices;

public interface ICategoryDbService
{
    /// <summary>All categories in display order.</summary>
    Task<IReadOnlyList<CategoryEntity>> GetAllAsync(CancellationToken ct = default);
}
