using Microsoft.EntityFrameworkCore;
using User.Domain.Entities;

namespace User.Infrastructure.Persistence;

// Narrow context: User service only sees the User entity. Migrations are owned
// by the Migrator — this context only maps (specs/02).
public class UserDbContext(DbContextOptions<UserDbContext> options) : DbContext(options)
{
    public DbSet<User.Domain.Entities.User> Users => Set<User.Domain.Entities.User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User.Domain.Entities.User>(b =>
        {
            b.ToTable("users");
            b.HasKey(x => x.Id);
            b.Property(x => x.Name).HasMaxLength(64);
            b.Property(x => x.PasswordHash).HasMaxLength(255);
            b.HasIndex(x => x.Name).IsUnique();
        });
    }
}
