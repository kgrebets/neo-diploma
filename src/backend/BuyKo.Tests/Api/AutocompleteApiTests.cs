using System.Net;
using System.Net.Http.Json;
using BuyKo.Services.Search;
using Microsoft.AspNetCore.Mvc.Testing;

namespace BuyKo.Tests.Api;

public sealed class AutocompleteApiTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task ReturnsProductsAndCategories_ForThreeCharacters()
    {
        var royal = await _client.GetFromJsonAsync<SuggestionsDto>("/api/v1/autocomplete?q=roy");
        var cats = await _client.GetFromJsonAsync<SuggestionsDto>("/api/v1/autocomplete?q=кот");

        Assert.NotNull(royal);
        Assert.NotEmpty(royal.Products);
        Assert.All(royal.Products, p => Assert.Contains("Royal", p.Name));
        Assert.Contains(cats!.Categories, c => c.Slug == "cat-food");
    }

    [Fact]
    public async Task LimitsProducts()
    {
        var result = await _client.GetFromJsonAsync<SuggestionsDto>("/api/v1/autocomplete?q=для&limit=2");

        Assert.Equal(2, result!.Products.Count);
    }

    [Theory]
    [InlineData("/api/v1/autocomplete")]
    [InlineData("/api/v1/autocomplete?q=ro")]
    [InlineData("/api/v1/autocomplete?q=royal&limit=11")]
    public async Task InvalidQuery_Returns400(string url)
    {
        var response = await _client.GetAsync(url);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }
}
