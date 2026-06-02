namespace Finance.Domain.Entities;

// Favorites live in Finance, not User: User is identity, Finance is the financial
// domain. Bound to the user via the JWT `sub` claim (specs/06).
public class UserFavorite
{
    public Guid UserId { get; set; }
    public int CurrencyId { get; set; }
}
