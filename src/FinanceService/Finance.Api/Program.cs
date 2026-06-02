using Finance.Api.Auth;
using Finance.Api.Endpoints;
using Finance.Api.Middleware;
using Finance.Application;
using Finance.Infrastructure;
using Microsoft.OpenApi.Models;
using Serilog;
using Serilog.Formatting.Compact;

namespace Finance.Api;

// Explicit Program so the Smoke test can target WebApplicationFactory<Finance.Api.Program>.
public partial class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.Host.UseSerilog((ctx, _, cfg) => cfg
            .ReadFrom.Configuration(ctx.Configuration)
            .Enrich.FromLogContext()
            .WriteTo.Console(new CompactJsonFormatter()));

        builder.Services.AddFinanceApplication();
        builder.Services.AddFinanceInfrastructure(builder.Configuration);
        builder.Services.AddJwtAuthentication(builder.Configuration);

        builder.Services.AddProblemDetails();
        builder.Services.AddExceptionHandler<ValidationExceptionHandler>();

        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen(SwaggerWithBearer);

        var app = builder.Build();

        app.UseCorrelationId();
        app.UseExceptionHandler();
        app.UseSerilogRequestLogging();

        app.UseSwagger();
        app.UseSwaggerUI();

        app.UseAuthentication();
        app.UseAuthorization();

        app.MapFinanceEndpoints();
        app.MapGet("/health", () => Results.Ok(new { status = "ok" })).AllowAnonymous();

        app.Run();
    }

    private static void SwaggerWithBearer(Swashbuckle.AspNetCore.SwaggerGen.SwaggerGenOptions o)
    {
        o.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
        });
        o.AddSecurityRequirement(new OpenApiSecurityRequirement
        {
            [new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer",
                },
            }] = Array.Empty<string>(),
        });
    }
}
