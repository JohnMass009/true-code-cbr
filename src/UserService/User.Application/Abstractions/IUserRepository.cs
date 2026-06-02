using UserEntity = User.Domain.Entities.User;

namespace User.Application.Abstractions;

public interface IUserRepository
{
    Task<UserEntity?> GetByNameAsync(string name, CancellationToken ct);

    // Returns false if the username is already taken (unique violation caught at
    // the Infrastructure boundary). Lets the handler return 409 without leaking
    // Npgsql/EF types into Application.
    Task<bool> AddAsync(UserEntity user, CancellationToken ct);
}
