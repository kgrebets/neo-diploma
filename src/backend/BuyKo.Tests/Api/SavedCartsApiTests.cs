using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using BuyKo.Services.SavedCarts;
using BuyKo.Tests.Database;

namespace BuyKo.Tests.Api;

/// <summary>Saved carts over HTTP. Every test registers its own user, so the shared API database stays independent.</summary>
[Collection(DatabaseCollection.Name)]
public sealed class SavedCartsApiTests(DatabaseFixture database)
{
    private readonly ApiFactory factory = database.Api;

    [Theory]
    [InlineData("GET", "/api/v1/saved-carts")]
    [InlineData("POST", "/api/v1/saved-carts")]
    [InlineData("DELETE", "/api/v1/saved-carts/1")]
    public async Task WithoutSession_Returns401ProblemDetails(string method, string url)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), url)
        {
            Content = method == "POST" ? JsonContent.Create(new { items = new[] { new { productId = 1, quantity = 1 } } }) : null,
        };

        var response = await factory.CreateClient().SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Save_List_Delete()
    {
        var client = await SignedInClientAsync();

        var save = await client.PostAsJsonAsync("/api/v1/saved-carts", new
        {
            items = new[] { new { productId = 1, quantity = 2 }, new { productId = 6, quantity = 1 } },
        });

        Assert.Equal(HttpStatusCode.Created, save.StatusCode);
        using (var body = JsonDocument.Parse(await save.Content.ReadAsStringAsync()))
        {
            var root = body.RootElement;
            Assert.True(root.GetProperty("id").GetInt32() > 0);
            Assert.True(root.TryGetProperty("createdAt", out _));
            var item = root.GetProperty("items")[0];
            Assert.Equal(
                ["productId", "name", "imageUrl", "quantity"],
                item.EnumerateObject().Select(p => p.Name));
        }

        var saved = (await save.Content.ReadFromJsonAsync<SavedCartDto>())!;
        Assert.Equal([(1, 2), (6, 1)], saved.Items.Select(i => (i.ProductId, i.Quantity)).Order());

        var list = await client.GetFromJsonAsync<List<SavedCartDto>>("/api/v1/saved-carts");
        Assert.Equal([saved.Id], list!.Select(c => c.Id));

        var delete = await client.DeleteAsync($"/api/v1/saved-carts/{saved.Id}");
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        Assert.Empty((await client.GetFromJsonAsync<List<SavedCartDto>>("/api/v1/saved-carts"))!);
        Assert.Equal(HttpStatusCode.NotFound, (await client.DeleteAsync($"/api/v1/saved-carts/{saved.Id}")).StatusCode);
    }

    [Fact]
    public async Task SomeoneElsesCart_IsInvisible_AndCannotBeDeleted()
    {
        var owner = await SignedInClientAsync();
        var saved = (await (await owner.PostAsJsonAsync("/api/v1/saved-carts", new
        {
            items = new[] { new { productId = 1, quantity = 1 } },
        })).Content.ReadFromJsonAsync<SavedCartDto>())!;

        var stranger = await SignedInClientAsync();

        Assert.Empty((await stranger.GetFromJsonAsync<List<SavedCartDto>>("/api/v1/saved-carts"))!);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.DeleteAsync($"/api/v1/saved-carts/{saved.Id}")).StatusCode);
        Assert.Single((await owner.GetFromJsonAsync<List<SavedCartDto>>("/api/v1/saved-carts"))!);
    }

    [Theory]
    [InlineData("""{ "items": [] }""")]
    [InlineData("""{ "items": [ { "productId": 1, "quantity": 100 } ] }""")]
    [InlineData("""{ "items": [ { "productId": 1, "quantity": 1 }, { "productId": 1, "quantity": 2 } ] }""")]
    [InlineData("""{ "items": [ { "productId": 999999, "quantity": 1 } ] }""")]
    public async Task InvalidCart_Returns400ProblemDetails(string json)
    {
        var client = await SignedInClientAsync();

        var response = await client.PostAsync(
            "/api/v1/saved-carts", new StringContent(json, Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    private async Task<HttpClient> SignedInClientAsync()
    {
        var client = factory.CreateClient();
        var register = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            email = $"carts-{Guid.NewGuid():N}@example.com",
            password = "Secret123",
            name = "Покупець",
        });
        register.EnsureSuccessStatusCode();
        return client;
    }
}
