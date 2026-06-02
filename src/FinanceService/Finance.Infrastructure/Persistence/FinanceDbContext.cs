using Finance.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Finance.Infrastructure.Persistence;

// Currency is mapped read-only by contract (written only by CurrencyFetcher);
// UserFavorite is read-write. No migrations here — owned by Migrator (specs/02).
public class FinanceDbContext(DbContextOptions<FinanceDbContext> options) : DbContext(options)
{
    public DbSet<Currency> Currency => Set<Currency>();
    public DbSet<UserFavorite> UserFavorites => Set<UserFavorite>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Currency>(b =>
        {
            b.ToTable("currency");
            b.HasKey(x => x.Id);
            b.Property(x => x.Code).HasMaxLength(3);
            b.Property(x => x.Name).HasMaxLength(64);
            // Explicit precision so the model matches the Migrator DDL; otherwise
            // Npgsql may map decimal to unconstrained numeric -> silent mismatch.
            b.Property(x => x.Rate).HasPrecision(18, 6);
        });

        modelBuilder.Entity<UserFavorite>(b =>
        {
            b.ToTable("user_favorites");
            b.HasKey(x => new { x.UserId, x.CurrencyId });
        });
    }
}
