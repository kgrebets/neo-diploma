using BuyKo.Data.Database;
using BuyKo.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BuyKo.Data.DbServices;

internal sealed class UserDbService(BuyKoDbContext db) : IUserDbService
{
    public Task<UserEntity?> FindByEmailAsync(string normalizedEmail, CancellationToken ct = default) =>
        db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Email == normalizedEmail, ct);

    public Task<UserEntity?> GetByIdAsync(int id, CancellationToken ct = default) =>
        db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id, ct);

    public async Task<bool> TryAddAsync(UserEntity user, CancellationToken ct = default)
    {
        db.Users.Add(user);
        try
        {
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // The unique index on email decides, so two registrations at the same moment cannot both win.
            db.Entry(user).State = EntityState.Detached;
            return false;
        }
    }
}
