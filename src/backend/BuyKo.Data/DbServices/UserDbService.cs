using BuyKo.Data.Entities;
using BuyKo.Data.InMemory;

namespace BuyKo.Data.DbServices;

/// <summary>In-memory users: registrations live until the API restarts; the seeded demo account always exists.</summary>
internal sealed class UserDbService(InMemoryDatabase db) : IUserDbService
{
    public Task<UserEntity?> FindByEmailAsync(string normalizedEmail, CancellationToken ct = default) =>
        Task.FromResult(db.FindUser(u => u.Email == normalizedEmail));

    public Task<UserEntity?> GetByIdAsync(int id, CancellationToken ct = default) =>
        Task.FromResult(db.FindUser(u => u.Id == id));

    public Task<bool> TryAddAsync(UserEntity user, CancellationToken ct = default) =>
        Task.FromResult(db.TryAddUser(user));
}
