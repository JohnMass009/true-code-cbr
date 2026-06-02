using Finance.Application.Abstractions;
using Finance.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Finance.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddFinanceInfrastructure(
        this IServiceCollection services, IConfiguration configuration)
    {
        var connStr = configuration.GetConnectionString("Default");
        services.AddDbContext<FinanceDbContext>(opts =>
            opts.UseNpgsql(connStr).UseSnakeCaseNamingConvention());

        services.AddScoped<ICurrencyRepository, CurrencyRepository>();
        services.AddScoped<IFavoritesRepository, FavoritesRepository>();

        return services;
    }
}
