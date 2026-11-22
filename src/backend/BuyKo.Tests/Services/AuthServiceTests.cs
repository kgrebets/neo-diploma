using BuyKo.Data.DbServices;
using BuyKo.Services.Auth;
using BuyKo.Tests.Database;
using static BuyKo.Tests.TestData;

namespace BuyKo.Tests.Services;

[Collection(DatabaseCollection.Name)]
public sealed class AuthServiceTests
{
    private readonly DatabaseFixture _database;
    private readonly AuthService _service;

    public AuthServiceTests(DatabaseFixture database)
    {
        _database = database;
        _service = new AuthService(new UserDbService(database.Seed()), new Pbkdf2PasswordHasher(), new FixedTime(Now));
    }

    [Fact]
    public async Task Register_NormalizesEmail_AndTrimsName()
    {
        var result = await _service.RegisterAsync(new RegisterCommand("  Kostya@Gmail.COM ", "Qwerty123", "  Костя "));

        Assert.False(result.EmailTaken);
        Assert.Equal(new UserDto(1, "kostya@gmail.com", "Костя"), result.User);
    }

    [Fact]
    public async Task Register_SameEmailTwice_IsRejected()
    {
        await _service.RegisterAsync(new RegisterCommand("kostya@gmail.com", "Qwerty123", "Костя"));

        var second = await _service.RegisterAsync(new RegisterCommand("KOSTYA@gmail.com", "Other1234", "Інший"));

        Assert.True(second.EmailTaken);
    }

    [Fact]
    public async Task Login_WithCorrectPassword_ReturnsUser_CaseInsensitiveEmail()
    {
        await _service.RegisterAsync(new RegisterCommand("kostya@gmail.com", "Qwerty123", "Костя"));

        var user = await _service.LoginAsync("KOSTYA@gmail.com", "Qwerty123");

        Assert.Equal("Костя", user?.Name);
    }

    [Theory]
    [InlineData("kostya@gmail.com", "wrong-pass1")]
    [InlineData("nobody@gmail.com", "Qwerty123")]
    public async Task Login_WithWrongCredentials_ReturnsNull(string email, string password)
    {
        await _service.RegisterAsync(new RegisterCommand("kostya@gmail.com", "Qwerty123", "Костя"));

        Assert.Null(await _service.LoginAsync(email, password));
    }

    [Fact]
    public async Task SeededDemoAccount_CanSignIn()
    {
        var db = await _database.SeedDemoAsync();
        var service = new AuthService(new UserDbService(db), new Pbkdf2PasswordHasher(), TimeProvider.System);

        var user = await service.LoginAsync("kostya@gmail.com", "Qwerty123");

        Assert.NotNull(user);
    }

    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
