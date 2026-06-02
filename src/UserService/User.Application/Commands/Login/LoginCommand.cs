namespace User.Application.Commands.Login;

// Login is a command, not a query: it has a side effect — issuing a token
// (creating a session artifact). Queries are idempotent/cacheable; login is not.
public sealed record LoginCommand(string Name, string Password);
