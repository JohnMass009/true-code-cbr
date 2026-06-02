namespace Finance.Application.Commands.SetFavorites;

public sealed record SetFavoritesCommand(Guid UserId, IReadOnlyList<string> Codes);
