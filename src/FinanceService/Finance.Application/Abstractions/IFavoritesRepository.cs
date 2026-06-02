namespace Finance.Application.Abstractions;

public interface IFavoritesRepository
{
    Task<IReadOnlyList<string>> GetCodesAsync(Guid userId, CancellationToken ct);

    // Full replace of the user's favorite set. Implementation serializes
    // concurrent PUTs of the same user via a transaction-scoped advisory lock
    // (last-write-wins without PK violation) — see specs/06.
    Task ReplaceAsync(Guid userId, IReadOnlyCollection<string> codes, CancellationToken ct);
}
