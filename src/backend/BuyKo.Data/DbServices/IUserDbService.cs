using BuyKo.Data.Entities;

namespace BuyKo.Data.DbServices;

public interface IUserDbService
{
    /// <summary>User with the given normalized email, or null.</summary>
    Task<UserEntity?> FindByEmailAsync(string normalizedEmail, CancellationToken ct = default);

    Task<UserEntity?> GetByIdAsync(int id, CancellationToken ct = default);

    /// <summary>
    /// Adds the user and assigns its <see cref="UserEntity.Id"/>.
    /// Returns false (and adds nothing) when the email is already registered.
    /// </summary>
    Task<bool> TryAddAsync(UserEntity user, CancellationToken ct = default);
}
