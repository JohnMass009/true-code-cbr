using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;
using Serilog.Formatting.Compact;

namespace Migrator;

public static class Program
{
    // Fixed bigint key for pg_advisory_lock, documented here. A second Migrator
    // (e.g. parallel K8s Job during rolling deploy) blocks on this key, then sees
    // migrations already applied via __EFMigrationsHistory and exits 0.
    private const long AdvisoryLockKey = 0xC0FFEE; // 12648430

    public static async Task<int> Main(string[] args)
    {
        Log.Logger = new LoggerConfiguration()
            .WriteTo.Console(new CompactJsonFormatter())
            .CreateLogger();

        try
        {
            var builder = Host.CreateApplicationBuilder(args);

            // Fail-fast: connection string (secret) must come from ENV.
            var connStr = builder.Configuration.GetConnectionString("Default");
            if (string.IsNullOrWhiteSpace(connStr))
            {
                Log.Fatal("ConnectionStrings__Default is not set");
                return 2;
            }

            // Route host/EF logs through Serilog too, so everything is console JSON.
            builder.Services.AddSerilog();

            builder.Services.AddDbContext<MigrationDbContext>(opts =>
                opts.UseNpgsql(connStr).UseSnakeCaseNamingConvention());

            using var host = builder.Build();
            using var scope = host.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<MigrationDbContext>();

            // Session-level advisory lock guards against parallel Migrator runs.
            var conn = db.Database.GetDbConnection();
            await conn.OpenAsync();
            await using (var lockCmd = conn.CreateCommand())
            {
                lockCmd.CommandText = $"SELECT pg_advisory_lock({AdvisoryLockKey})";
                await lockCmd.ExecuteNonQueryAsync();
            }

            try
            {
                await db.Database.MigrateAsync();
                Log.Information("Migrations applied successfully");
            }
            finally
            {
                await using var unlockCmd = conn.CreateCommand();
                unlockCmd.CommandText = $"SELECT pg_advisory_unlock({AdvisoryLockKey})";
                await unlockCmd.ExecuteNonQueryAsync();
            }

            return 0;
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Migration failed");
            return 1;
        }
        finally
        {
            await Log.CloseAndFlushAsync();
        }
    }
}
