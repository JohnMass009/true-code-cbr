namespace User.Application.Commands.RegisterUser;

public sealed record RegisterUserCommand(string Name, string Password);

public sealed record RegisterUserResult(Guid Id, string Name);
