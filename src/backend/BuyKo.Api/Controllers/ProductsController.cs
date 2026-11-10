using System.ComponentModel.DataAnnotations;
using BuyKo.Services.Common;
using BuyKo.Services.Products;
using Microsoft.AspNetCore.Mvc;

namespace BuyKo.Api.Controllers;

/// <summary>Product search, category listing and the product page.</summary>
[ApiController]
[Route("api/v1/products")]
public sealed class ProductsController(IProductService productService) : ControllerBase
{
    /// <summary>Products filtered by free-text query and/or category slug, one page at a time.</summary>
    /// <param name="q">Text matched against product name and brand.</param>
    /// <param name="category">Category slug, e.g. "cat-food".</param>
    /// <param name="page">1-based page number.</param>
    /// <param name="limit">Page size, 1–50.</param>
    /// <param name="ct">Request cancellation.</param>
    [HttpGet]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<ActionResult<PagedResult<ProductListItemDto>>> List(
        [FromQuery] string? q,
        [FromQuery] string? category,
        [FromQuery, Range(1, ProductQuery.MaxPage)] int page = ProductQuery.DefaultPage,
        [FromQuery, Range(1, ProductQuery.MaxLimit)] int limit = ProductQuery.DefaultLimit,
        CancellationToken ct = default) =>
        Ok(await productService.ListAsync(new ProductQuery(q, category, page, limit), ct));

    /// <summary>Product with every store's offer.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<ProductDetailsDto>> GetById(int id, CancellationToken ct)
    {
        var product = await productService.GetByIdAsync(id, ct);
        return product is null ? NotFound() : product;
    }

    /// <summary>Alternatives: other products of the same category, available and closest in price first.</summary>
    /// <param name="id">Product id.</param>
    /// <param name="limit">Number of products, 1–12.</param>
    /// <param name="ct">Request cancellation.</param>
    [HttpGet("{id:int}/similar")]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<IReadOnlyList<ProductListItemDto>>> GetSimilar(
        int id,
        [FromQuery, Range(1, IProductService.MaxSimilarLimit)] int limit = IProductService.DefaultSimilarLimit,
        CancellationToken ct = default)
    {
        var similar = await productService.GetSimilarAsync(id, limit, ct);
        return similar is null ? NotFound() : Ok(similar);
    }
}
