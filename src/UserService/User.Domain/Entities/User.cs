namespace User.Domain.Entities;

// Simple entity, no Value Objects: one validation site (FluentValidation on the
// command), one field, one service — VO here would be DDD-fetishism (specs/05).
public class User
{
    public Guid Id { get; set; }
    public string Name { get; set; } = null!;
    public string PasswordHash { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
}
