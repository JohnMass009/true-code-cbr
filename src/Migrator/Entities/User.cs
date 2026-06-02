namespace Migrator.Entities;

// Canonical schema entity. Migrator owns the full schema; each service has its
// own narrow copy of the entities it needs (see specs/02-database.md).
public class User
{
    public Guid Id { get; set; }
    public string Name { get; set; } = null!;
    public string PasswordHash { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
}
