using CurrencyFetcher.Models;
using CurrencyFetcher.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CurrencyFetcher;

public sealed class CurrencyUpserter(CurrencyDbContext db)
{
    // One transaction for the whole batch: either all rates update or none.
    // No partial state. UPSERT by `code` (UNIQUE) is idempotent.
    public async Task UpsertAsync(IReadOnlyList<CbrCurrency> currencies, CancellationToken ct)
    {
        if (currencies.Count == 0)
            return;

        await using var tx = await db.Database.BeginTransactionAsync(ct);

        var now = DateTime.UtcNow;
        foreach (var c in currencies)
        {
            await db.Database.ExecuteSqlInterpolatedAsync($@"
                INSERT INTO currency (code, name, nominal, rate, updated_at)
                VALUES ({c.Code}, {c.Name}, {c.Nominal}, {c.Rate}, {now})
                ON CONFLICT (code) DO UPDATE SET
                    name = EXCLUDED.name,
                    nominal = EXCLUDED.nominal,
                    rate = EXCLUDED.rate,
                    updated_at = EXCLUDED.updated_at
            ", ct);
        }

        await tx.CommitAsync(ct);
    }
}
