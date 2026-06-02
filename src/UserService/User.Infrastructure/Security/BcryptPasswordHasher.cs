using User.Application.Abstractions;

namespace User.Infrastructure.Security;

// Work factor 11: ~100ms/hash on a modern CPU; OWASP 2023 recommends >=10 for
// BCrypt; 12 adds noticeable login latency. Argon2id would be the prod choice.
public sealed class BcryptPasswordHasher : IPasswordHasher
{
    private const int WorkFactor = 11;

    public string Hash(string password) => BCrypt.Net.BCrypt.HashPassword(password, WorkFactor);

    public bool Verify(string password, string hash) => BCrypt.Net.BCrypt.Verify(password, hash);
}
