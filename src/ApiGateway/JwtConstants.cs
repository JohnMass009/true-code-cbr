namespace ApiGateway;

// Duplicated per service (no Shared project). Must match User.Infrastructure.
public static class JwtConstants
{
    public const string Issuer = "tz-work-ai.user-service";
    public const string Audience = "tz-work-ai.api";
}
