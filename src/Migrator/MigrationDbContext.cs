using Microsoft.EntityFrameworkCore;
using Migrator.Entities;

namespace Migrator;

// The single owner of the database schema. snake_case is applied globally via
// UseSnakeCaseNamingConvention() in Program.cs, so model stays PascalCase C#.
public class MigrationDbContext(DbContextOptions<MigrationDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Currency> Currency => Set<Currency>();
    public DbSet<UserFavorite> UserFavorites => Set<UserFavorite>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(b =>
        {
            b.ToTable("users");
            b.HasKey(x => x.Id);
            b.Property(x => x.Name).HasMaxLength(64).IsRequired();
            b.Property(x => x.PasswordHash).HasMaxLength(255).IsRequired();
            b.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
            b.HasIndex(x => x.Name).IsUnique();
        });

        modelBuilder.Entity<Currency>(b =>
        {
            b.ToTable("currency");
            b.HasKey(x => x.Id);
            b.Property(x => x.Code).HasMaxLength(3).IsRequired();
            b.Property(x => x.Name).HasMaxLength(64).IsRequired();
            b.Property(x => x.Nominal).HasDefaultValue(1);
            b.Property(x => x.Rate).HasPrecision(18, 6);
            b.HasIndex(x => x.Code).IsUnique();
        });

        modelBuilder.Entity<UserFavorite>(b =>
        {
            b.ToTable("user_favorites");
            b.HasKey(x => new { x.UserId, x.CurrencyId });
            // FK to currency without ON DELETE CASCADE: Fetcher only UPSERTs, never
            // deletes, so RESTRICT (default) is safe (see specs/02-database.md).
            b.HasOne<Currency>()
                .WithMany()
                .HasForeignKey(x => x.CurrencyId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
