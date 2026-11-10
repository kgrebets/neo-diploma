using System.Net;
using System.Net.Http.Json;
using BuyKo.Services.Optimization;
using Microsoft.AspNetCore.Mvc.Testing;

namespace BuyKo.Tests.Api;

public sealed class OptimizeApiTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task DemoCart_ReturnsBothPlansAndBaselines()
    {
        // 1: Royal Canin Indoor 2 kg (A 689, B 642, C 598); 6: Brit (A 579, B 612); 4: Whiskas (nobody has it).
        var response = await _client.PostAsJsonAsync("/api/v1/optimize", new
        {
            items = new[] { new { productId = 1, quantity = 1 }, new { productId = 6, quantity = 1 }, new { productId = 4, quantity = 2 } },
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<CartOptimizationDto>();
        Assert.NotNull(result);

        var cheapest = result.Plans.Single(p => p.Strategy == "minTotalPrice");
        var fewest = result.Plans.Single(p => p.Strategy == "minStores");
        Assert.Equal((598m + 579m, 2), (cheapest.Total, cheapest.StoresCount));
        Assert.Equal((642m + 612m, 1), (fewest.Total, fewest.StoresCount));
        Assert.Equal(1254m, result.BestSingleStoreTotal);
        Assert.Equal(689m + 612m, result.MaxTotal);
        Assert.Equal((4, "noOffers"), (result.Unavailable.Single().ProductId, result.Unavailable.Single().Reason));
    }

    [Theory]
    [InlineData("""{ "items": [] }""")]
    [InlineData("""{ "items": [ { "productId": 1, "quantity": 0 } ] }""")]
    [InlineData("""{ "items": [ { "productId": 1, "quantity": 100 } ] }""")]
    [InlineData("""{ "items": [ { "productId": 1, "quantity": 1 }, { "productId": 1, "quantity": 2 } ] }""")]
    public async Task InvalidCart_Returns400(string body)
    {
        var response = await _client.PostAsync(
            "/api/v1/optimize", new StringContent(body, System.Text.Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task UnknownProduct_IsReportedAsNotFound()
    {
        var response = await _client.PostAsJsonAsync("/api/v1/optimize", new { items = new[] { new { productId = 999999, quantity = 1 } } });
        var result = await response.Content.ReadFromJsonAsync<CartOptimizationDto>();

        Assert.Equal("notFound", result!.Unavailable.Single().Reason);
        Assert.All(result.Plans, plan => Assert.Equal(0m, plan.Total));
    }
}
