namespace User.Infrastructure.Auth;

// Issuer/Audience are code constants, not config: fewer knobs, fewer ways for
// issuer (User) and audience (Finance/Gateway) to drift apart (specs/07).
public static class JwtConstants
{
    public const string Issuer = "tz-work-ai.user-service";
    public const string Audience = "tz-work-ai.api";
    public const int TokenLifetimeSeconds = 3600; // 1 hour
}
