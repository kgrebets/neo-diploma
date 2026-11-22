using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BuyKo.Services.Auth;
using BuyKo.Tests.Database;

namespace BuyKo.Tests.Api;

/// <summary>Cookie session flows over HTTP. Every test uses its own client (own cookie jar).</summary>
[Collection(DatabaseCollection.Name)]
public sealed class AuthApiTests(DatabaseFixture database)
{
    private readonly ApiFactory factory = database.Api;

    private static string UniqueEmail() => $"user-{Guid.NewGuid():N}@example.com";

    [Fact]
    public async Task Me_WithoutSession_Returns401ProblemDetails()
    {
        var response = await factory.CreateClient().GetAsync("/api/v1/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task SeededUser_LogsIn_ThenMe_ThenLogout()
    {
        var client = factory.CreateClient();

        var login = await client.PostAsJsonAsync("/api/v1/auth/login", new { email = "kostya@gmail.com", password = "Qwerty123" });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.Contains(login.Headers.GetValues("Set-Cookie"), c => c.StartsWith("buyko.auth=") && c.Contains("httponly"));

        var me = await client.GetFromJsonAsync<UserDto>("/api/v1/auth/me");
        Assert.Equal("kostya@gmail.com", me?.Email);

        var logout = await client.PostAsync("/api/v1/auth/logout", null);
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Login_WrongPassword_Returns401()
    {
        var response = await factory.CreateClient().PostAsJsonAsync(
            "/api/v1/auth/login", new { email = "kostya@gmail.com", password = "Wrong12345" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Register_CreatesAccount_AndSignsIn()
    {
        var client = factory.CreateClient();
        var email = UniqueEmail();

        var register = await client.PostAsJsonAsync("/api/v1/auth/register", new { email, password = "Secret123", name = "Оля" });

        Assert.Equal(HttpStatusCode.Created, register.StatusCode);
        var me = await client.GetFromJsonAsync<UserDto>("/api/v1/auth/me");
        Assert.Equal(new { Email = email, Name = "Оля" }, new { me!.Email, me.Name });
    }

    [Fact]
    public async Task Register_ExistingEmail_Returns409()
    {
        var response = await factory.CreateClient().PostAsJsonAsync(
            "/api/v1/auth/register", new { email = "KOSTYA@gmail.com", password = "Secret123", name = "Двійник" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Register_InvalidInput_Returns400_WithErrorsPerJsonField()
    {
        var response = await factory.CreateClient().PostAsJsonAsync(
            "/api/v1/auth/register", new { email = "not-an-email", password = "short", name = "" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var errorKeys = body.RootElement.GetProperty("errors").EnumerateObject().Select(p => p.Name).ToHashSet();
        Assert.Superset(new HashSet<string> { "email", "password", "name" }, errorKeys);
    }

    [Fact]
    public async Task Register_PasswordWithoutDigit_Returns400()
    {
        var response = await factory.CreateClient().PostAsJsonAsync(
            "/api/v1/auth/register", new { email = UniqueEmail(), password = "OnlyLetters", name = "Оля" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
