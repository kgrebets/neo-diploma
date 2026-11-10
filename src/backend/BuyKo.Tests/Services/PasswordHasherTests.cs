using BuyKo.Services.Auth;

namespace BuyKo.Tests.Services;

public sealed class PasswordHasherTests
{
    private readonly Pbkdf2PasswordHasher _hasher = new();

    [Fact]
    public void Hash_ThenVerify_AcceptsOnlyTheOriginalPassword()
    {
        var hash = _hasher.Hash("Qwerty123");

        Assert.True(_hasher.Verify("Qwerty123", hash));
        Assert.False(_hasher.Verify("qwerty123", hash));
        Assert.DoesNotContain("Qwerty123", hash);
    }

    [Fact]
    public void Hash_UsesRandomSalt()
    {
        Assert.NotEqual(_hasher.Hash("Qwerty123"), _hasher.Hash("Qwerty123"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("plain-text")]
    [InlineData("pbkdf2-sha256$abc$AAAA$AAAA")]
    [InlineData("pbkdf2-sha256$1000$not-base64$AAAA")]
    public void Verify_RejectsMalformedHashes(string hash)
    {
        Assert.False(_hasher.Verify("Qwerty123", hash));
    }
}
