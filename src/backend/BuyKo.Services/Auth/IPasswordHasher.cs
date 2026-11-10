namespace BuyKo.Services.Auth;

/// <summary>One-way password hashing. Only hashes are stored; plain passwords never leave the request.</summary>
public interface IPasswordHasher
{
    string Hash(string password);

    bool Verify(string password, string hash);
}
