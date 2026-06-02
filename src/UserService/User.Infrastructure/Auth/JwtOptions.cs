namespace User.Infrastructure.Auth;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    // Secret comes from ENV (JWT__SECRET), never appsettings. Min 32 bytes —
    // validated fail-fast at startup in Program.cs.
    public string Secret { get; set; } = string.Empty;
}
