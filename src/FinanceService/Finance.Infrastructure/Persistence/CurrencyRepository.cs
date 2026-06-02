using Finance.Application.Abstractions;
using Finance.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Finance.Infrastructure.Persistence;

public sealed class CurrencyRepository(FinanceDbContext db) : ICurrencyRepository
{
    public async Task<IReadOnlyList<Currency>> GetAllAsync(CancellationToken ct)
        => await db.Currency.AsNoTracking().OrderBy(c => c.Code).ToListAsync(ct);

    public async Task<IReadOnlyList<Currency>> GetForUserAsync(Guid userId, CancellationToken ct)
        => await db.UserFavorites
            .Where(f => f.UserId == userId)
            .Join(db.Currency, f => f.CurrencyId, c => c.Id, (_, c) => c)
            .AsNoTracking()
            .OrderBy(c => c.Code)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<string>> GetExistingCodesAsync(
        IReadOnlyCollection<string> codes, CancellationToken ct)
        => await db.Currency
            .Where(c => codes.Contains(c.Code))
            .Select(c => c.Code)
            .ToListAsync(ct);
}
