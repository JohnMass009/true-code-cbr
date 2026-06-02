using Microsoft.EntityFrameworkCore;
using Npgsql;
using User.Application.Abstractions;
using UserEntity = User.Domain.Entities.User;

namespace User.Infrastructure.Persistence;

public sealed class UserRepository(UserDbContext db) : IUserRepository
{
    public Task<UserEntity?> GetByNameAsync(string name, CancellationToken ct)
        => db.Users.FirstOrDefaultAsync(u => u.Name == name, ct);

    public async Task<bool> AddAsync(UserEntity user, CancellationToken ct)
    {
        db.Users.Add(user);
        try
        {
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23505" })
        {
            // Unique violation on users.name — concurrent registration of the
            // same username. Detach so the context stays usable, signal "taken".
            db.Entry(user).State = EntityState.Detached;
            return false;
        }
    }
}
