using BuyKo.Services.Categories;
using Microsoft.AspNetCore.Mvc;

namespace BuyKo.Api.Controllers;

/// <summary>Product categories for the home page grid and catalog filters.</summary>
[ApiController]
[Route("api/v1/categories")]
public sealed class CategoriesController(ICategoryService categoryService) : ControllerBase
{
    /// <summary>All categories in display order.</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CategoryDto>>> GetAll(CancellationToken ct) =>
        Ok(await categoryService.GetAllAsync(ct));
}
