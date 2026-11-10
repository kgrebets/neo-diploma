using System.Net;
using System.Net.Http.Json;
using BuyKo.Services.Categories;
using BuyKo.Services.Common;
using BuyKo.Services.Products;
using BuyKo.Services.Stores;
using Microsoft.AspNetCore.Mvc.Testing;

namespace BuyKo.Tests.Api;

/// <summary>End-to-end HTTP tests against the real app with the hardcoded demo data.</summary>
public sealed class CatalogApiTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Categories_ReturnsAllCategories_WithProducts()
    {
        var categories = await _client.GetFromJsonAsync<List<CategoryDto>>("/api/v1/categories");

        Assert.NotNull(categories);
        Assert.Equal(8, categories.Count);
        Assert.All(categories, c => Assert.True(c.ProductCount > 0, $"Category {c.Slug} has no products"));
    }

    [Fact]
    public async Task Stores_ReturnsThreeStores()
    {
        var stores = await _client.GetFromJsonAsync<List<StoreDto>>("/api/v1/stores");

        Assert.NotNull(stores);
        Assert.Equal(3, stores.Count);
    }

    [Fact]
    public async Task Products_FiltersByCategory()
    {
        var page = await _client.GetFromJsonAsync<PagedResult<ProductListItemDto>>(
            "/api/v1/products?category=cat-food&limit=50");

        Assert.NotNull(page);
        Assert.NotEmpty(page.Items);
        Assert.All(page.Items, p => Assert.Equal("cat-food", p.CategorySlug));
        Assert.Equal(page.Items.Count, page.TotalCount);
    }

    [Fact]
    public async Task Products_DefaultsToFirstPageOfTwenty()
    {
        var page = await _client.GetFromJsonAsync<PagedResult<ProductListItemDto>>("/api/v1/products");

        Assert.NotNull(page);
        Assert.Equal(1, page.Page);
        Assert.Equal(ProductQuery.DefaultLimit, page.Limit);
        Assert.True(page.Items.Count <= ProductQuery.DefaultLimit);
    }

    [Theory]
    [InlineData("/api/v1/products?limit=0")]
    [InlineData("/api/v1/products?limit=51")]
    [InlineData("/api/v1/products?page=0")]
    [InlineData("/api/v1/products?page=abc")]
    public async Task Products_InvalidPaging_Returns400ProblemDetails(string url)
    {
        var response = await _client.GetAsync(url);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task ProductById_ReturnsOffers_WithOneBest()
    {
        var product = await _client.GetFromJsonAsync<ProductDetailsDto>("/api/v1/products/1");

        Assert.NotNull(product);
        Assert.NotEmpty(product.Offers);
        Assert.Single(product.Offers, o => o.IsBest);
    }

    [Fact]
    public async Task ProductById_Unknown_Returns404ProblemDetails()
    {
        var response = await _client.GetAsync("/api/v1/products/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task CategoryImages_AreServed()
    {
        var categories = await _client.GetFromJsonAsync<List<CategoryDto>>("/api/v1/categories");
        Assert.NotNull(categories);

        foreach (var category in categories)
        {
            var response = await _client.GetAsync(category.ImageUrl);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("image/svg+xml", response.Content.Headers.ContentType?.MediaType);
        }
    }
}
