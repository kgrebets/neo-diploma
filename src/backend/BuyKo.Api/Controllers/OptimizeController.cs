using BuyKo.Api.Contracts;
using BuyKo.Services.Optimization;
using Microsoft.AspNetCore.Mvc;

namespace BuyKo.Api.Controllers;

/// <summary>Cart optimization: where to buy the cart cheaper.</summary>
[ApiController]
[Route("api/v1/optimize")]
public sealed class OptimizeController(IOptimizationService optimizationService) : ControllerBase
{
    /// <summary>
    /// Both purchase plans for the cart: minimum total price and minimum number of stores.
    /// Stateless: works for guests, prices are taken at the moment of the request.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<ActionResult<CartOptimizationDto>> Optimize(OptimizeRequest request, CancellationToken ct) =>
        Ok(await optimizationService.OptimizeAsync(
            request.Items.Select(i => new CartLine(i.ProductId, i.Quantity)).ToList(), ct));
}
