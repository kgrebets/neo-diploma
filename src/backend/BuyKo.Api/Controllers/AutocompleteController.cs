using System.ComponentModel.DataAnnotations;
using BuyKo.Services.Search;
using Microsoft.AspNetCore.Mvc;

namespace BuyKo.Api.Controllers;

/// <summary>Search box suggestions.</summary>
[ApiController]
[Route("api/v1/autocomplete")]
public sealed class AutocompleteController(ISearchService searchService) : ControllerBase
{
    /// <summary>Categories and products matching the text (at least 3 characters).</summary>
    /// <param name="q">Search text, 3–100 characters.</param>
    /// <param name="limit">Maximum number of products, 1–10.</param>
    /// <param name="ct">Request cancellation.</param>
    [HttpGet]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<ActionResult<SuggestionsDto>> Get(
        [FromQuery, Required, StringLength(ISearchService.MaxQueryLength, MinimumLength = ISearchService.MinQueryLength)] string q,
        [FromQuery, Range(1, ISearchService.MaxLimit)] int limit = ISearchService.DefaultLimit,
        CancellationToken ct = default) =>
        Ok(await searchService.SuggestAsync(q, limit, ct));
}
