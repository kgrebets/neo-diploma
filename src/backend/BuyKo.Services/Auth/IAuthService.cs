namespace BuyKo.Services.Auth;

/// <summary>Accounts: registration, credential check, profile lookup. Sessions (cookies) are the API's concern.</summary>
public interface IAuthService
{
    /// <summary>Creates an account. Email is normalized (trimmed, lower-case) and must be unique.</summary>
    Task<RegisterResult> RegisterAsync(RegisterCommand command, CancellationToken ct = default);

    /// <summary>The user when the email and password match, otherwise null (no hint which one was wrong).</summary>
    Task<UserDto?> LoginAsync(string email, string password, CancellationToken ct = default);

    Task<UserDto?> GetByIdAsync(int id, CancellationToken ct = default);
}
