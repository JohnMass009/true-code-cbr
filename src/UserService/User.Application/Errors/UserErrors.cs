using User.Application.Common;

namespace User.Application.Errors;

// Error types live next to Result/Error (Application/Common). They derive from
// the Application-level Error, so they belong in Application, not Domain —
// keeping User.Domain dependency-free (BCL only). See specs/05 reasoning.
public sealed record UsernameAlreadyTakenError(string Name)
    : Error("user.username_taken", $"User '{Name}' already exists");

// Same error for "user not found" and "wrong password" — no username
// enumeration via login.
public sealed record InvalidCredentialsError()
    : Error("user.invalid_credentials", "Invalid credentials");
