namespace Finance.Infrastructure.Auth;

// Duplicated per service on purpose (no Shared project). Must match the issuer
// in User.Infrastructure exactly, or Finance rejects User-issued tokens.
public static class JwtConstants
{
    public const string Issuer = "tz-work-ai.user-service";
    public const string Audience = "tz-work-ai.api";
}
