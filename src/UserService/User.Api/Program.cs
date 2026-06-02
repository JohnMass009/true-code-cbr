using Microsoft.OpenApi.Models;
using Serilog;
using Serilog.Formatting.Compact;
using User.Api.Auth;
using User.Api.Endpoints;
using User.Api.Middleware;
using User.Application;
using User.Infrastructure;

namespace User.Api;

// Explicit (non top-level) Program so the Smoke test can target
// WebApplicationFactory<User.Api.Program>.
public partial class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.Host.UseSerilog((ctx, _, cfg) => cfg
            .ReadFrom.Configuration(ctx.Configuration)
            .Enrich.FromLogContext()
            .WriteTo.Console(new CompactJsonFormatter()));

        builder.Services.AddUserApplication();
        builder.Services.AddUserInfrastructure(builder.Configuration);
        builder.Services.AddJwtAuthentication(builder.Configuration);

        builder.Services.AddProblemDetails();
        builder.Services.AddExceptionHandler<ValidationExceptionHandler>();

        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen(SwaggerWithBearer);

        var app = builder.Build();

        app.UseCorrelationId();
        app.UseExceptionHandler();
        app.UseSerilogRequestLogging();

        // Swagger always on: reviewer DX (specs/11). In prod it would be dev-only.
        app.UseSwagger();
        app.UseSwaggerUI();

        app.UseAuthentication();
        app.UseAuthorization();

        app.MapUserEndpoints();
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
