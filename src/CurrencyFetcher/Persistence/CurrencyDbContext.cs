using Microsoft.EntityFrameworkCore;

namespace CurrencyFetcher.Persistence;

public class CurrencyDbContext(DbContextOptions<CurrencyDbContext> options) : DbContext(options)
{
    public DbSet<Currency> Currency => Set<Currency>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Currency>(b =>
        {
            b.ToTable("currency");
            b.HasKey(x => x.Id);
            b.Property(x => x.Code).HasMaxLength(3);
            b.Property(x => x.Name).HasMaxLength(64);
            b.Property(x => x.Rate).HasPrecision(18, 6);
            b.HasIndex(x => x.Code).IsUnique();
        });
    }
}
