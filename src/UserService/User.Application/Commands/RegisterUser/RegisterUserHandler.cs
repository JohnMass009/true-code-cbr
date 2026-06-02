using User.Application.Abstractions;
using User.Application.Common;
using User.Application.Errors;

namespace User.Application.Commands.RegisterUser;

public sealed class RegisterUserHandler(
    IUserRepository repository,
    IPasswordHasher passwordHasher,
    TimeProvider clock)
    : IRequestHandler<RegisterUserCommand, Result<RegisterUserResult>>
{
    public async Task<Result<RegisterUserResult>> Handle(
        RegisterUserCommand command, CancellationToken cancellationToken)
    {
        var user = new Domain.Entities.User
        {
            Id = Guid.NewGuid(),
            Name = command.Name,
            PasswordHash = passwordHasher.Hash(command.Password),
            CreatedAt = clock.GetUtcNow().UtcDateTime,
        };

        // Idempotent registration: two parallel requests with the same username
        // race on the UNIQUE constraint; the loser is translated to 409 at the
        // repository boundary (returns false) instead of a 500 (specs/05).
        var created = await repository.AddAsync(user, cancellationToken);
        if (!created)
            return Result.Failure<RegisterUserResult>(new UsernameAlreadyTakenError(command.Name));

        return Result.Success(new RegisterUserResult(user.Id, user.Name));
    }
}
