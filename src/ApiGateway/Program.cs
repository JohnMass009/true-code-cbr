using System.Text;
using ApiGateway;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using Serilog.Formatting.Compact;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((ctx, _, cfg) => cfg
    .ReadFrom.Configuration(ctx.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console(new CompactJsonFormatter()));

builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

// JWT validation at the Gateway: cheap fail-fast for anonymous traffic before
// it ever reaches a service (defense in depth, specs/07). Same config as services.
var secret = builder.Configuration["Jwt:Secret"]
    ?? throw new InvalidOperationException("Jwt:Secret is not set");
var byteCount = Encoding.UTF8.GetByteCount(secret);
if (byteCount < 32)
    throw new InvalidOperationException($"Jwt:Secret must be at least 32 bytes; got {byteCount}");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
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

// Named policy referenced by protected YARP routes (AuthorizationPolicy:
// "authenticated"). NB: "default" and "anonymous" are reserved by YARP and must
// not be used as custom policy names.
builder.Services.AddAuthorization(opts =>
{
    opts.AddPolicy("authenticated", p => p.RequireAuthenticatedUser());
});

var app = builder.Build();

app.UseCorrelationId();
app.UseSerilogRequestLogging();
app.UseAuthentication();
app.UseAuthorization();

app.MapReverseProxy();
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.Run();
