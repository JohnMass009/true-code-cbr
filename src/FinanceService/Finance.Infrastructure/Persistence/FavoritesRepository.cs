using Finance.Application.Abstractions;
using Finance.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Finance.Infrastructure.Persistence;

public sealed class FavoritesRepository(FinanceDbContext db) : IFavoritesRepository
{
    public async Task<IReadOnlyList<string>> GetCodesAsync(Guid userId, CancellationToken ct)
        => await db.UserFavorites
            .Where(f => f.UserId == userId)
            .Join(db.Currency, f => f.CurrencyId, c => c.Id, (_, c) => c.Code)
            .OrderBy(code => code)
            .ToListAsync(ct);

    public async Task ReplaceAsync(Guid userId, IReadOnlyCollection<string> codes, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        // Per-user transaction-scoped advisory lock: two parallel PUTs of the
        // SAME user serialize (real last-write-wins, no PK violation); other
        // users never block each other. Lock releases on commit/rollback.
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({userId.ToString()}, 0))", ct);

        await db.UserFavorites.Where(f => f.UserId == userId).ExecuteDeleteAsync(ct);

        var ids = await db.Currency
            .Where(c => codes.Contains(c.Code))
            .Select(c => c.Id)
            .ToListAsync(ct);

        db.UserFavorites.AddRange(ids.Select(id => new UserFavorite { UserId = userId, CurrencyId = id }));
        await db.SaveChangesAsync(ct);

        await tx.CommitAsync(ct);
    }
}
