using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Migrator;

// Design-time factory used only by `dotnet ef migrations add`. The connection
// string is never opened at design time; it just configures the Npgsql provider
// so the model (and snake_case convention) can be built.
public class MigrationDbContextFactory : IDesignTimeDbContextFactory<MigrationDbContext>
{
    public MigrationDbContext CreateDbContext(string[] args)
    {
        var connStr = Environment.GetEnvironmentVariable("ConnectionStrings__Default")
            ?? "Host=localhost;Database=tzwork;Username=app;Password=changeme";

        var options = new DbContextOptionsBuilder<MigrationDbContext>()
            .UseNpgsql(connStr)
            .UseSnakeCaseNamingConvention()
            .Options;

        return new MigrationDbContext(options);
    }
}
