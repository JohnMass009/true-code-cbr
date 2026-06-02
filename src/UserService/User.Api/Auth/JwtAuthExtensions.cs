using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using User.Infrastructure.Auth;

namespace User.Api.Auth;

public static class JwtAuthExtensions
{
    // Defense in depth: the service validates the token even though the Gateway
    // already did (specs/07). Same secret/issuer/audience everywhere.
    public static IServiceCollection AddJwtAuthentication(
        this IServiceCollection services, IConfiguration configuration)
    {
        var secret = configuration["Jwt:Secret"]
            ?? throw new InvalidOperationException("Jwt:Secret is not set");

        // Fail-fast at startup, not on the first login (IDX10720 at runtime).
        var byteCount = Encoding.UTF8.GetByteCount(secret);
        if (byteCount < 32)
            throw new InvalidOperationException(
                $"Jwt:Secret must be at least 32 bytes; got {byteCount}");

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(opts =>
            {
                opts.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = JwtConstants.Issuer,
                    ValidAudience = JwtConstants.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)),
                    ValidateIssuerSigningKey = true,
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30),
                };
            });

        services.AddAuthorization();
        return services;
    }
}
