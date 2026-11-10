using BuyKo.Data.DbServices;
using BuyKo.Data.Entities;

namespace BuyKo.Services.Auth;

internal sealed class AuthService(IUserDbService userDb, IPasswordHasher hasher, TimeProvider time) : IAuthService
{
    public async Task<RegisterResult> RegisterAsync(RegisterCommand command, CancellationToken ct = default)
    {
        var user = new UserEntity
        {
            Email = NormalizeEmail(command.Email),
            Name = command.Name.Trim(),
            PasswordHash = hasher.Hash(command.Password),
            CreatedAt = time.GetUtcNow(),
        };

        return await userDb.TryAddAsync(user, ct)
            ? RegisterResult.Success(ToDto(user))
            : RegisterResult.DuplicateEmail();
    }

    public async Task<UserDto?> LoginAsync(string email, string password, CancellationToken ct = default)
    {
        var user = await userDb.FindByEmailAsync(NormalizeEmail(email), ct);
        if (user is null)
        {
            // Spend the same time as a real check, so response time does not reveal which emails exist.
            hasher.Hash(password);
            return null;
        }

        return hasher.Verify(password, user.PasswordHash) ? ToDto(user) : null;
    }

    public async Task<UserDto?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var user = await userDb.GetByIdAsync(id, ct);
        return user is null ? null : ToDto(user);
    }

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    private static UserDto ToDto(UserEntity user) => new(user.Id, user.Email, user.Name);
}
