namespace User.Application.Commands.Logout;

// Honest no-op. JWT is stateless; there is no server-side session to clear.
// See specs/07 for the trade-off (TTL 1h + client discards token).
public sealed record LogoutCommand;
