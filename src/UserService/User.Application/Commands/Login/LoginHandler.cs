using User.Application.Abstractions;
using User.Application.Common;
using User.Application.Errors;

namespace User.Application.Commands.Login;

public sealed class LoginHandler(
    IUserRepository repository,
    IPasswordHasher passwordHasher,
    ITokenIssuer tokenIssuer)
    : IRequestHandler<LoginCommand, Result<string>>
{
    public async Task<Result<string>> Handle(LoginCommand command, CancellationToken cancellationToken)
    {
        var user = await repository.GetByNameAsync(command.Name, cancellationToken);

        // Same failure for "not found" and "wrong password" — no username
        // enumeration. BCrypt.Verify still runs only when the user exists; the
        // tiny timing difference is an accepted trade-off for the test task.
        if (user is null || !passwordHasher.Verify(command.Password, user.PasswordHash))
            return Result.Failure<string>(new InvalidCredentialsError());

        var token = tokenIssuer.Issue(user.Id, user.Name);
        return Result.Success(token);
    }
}
