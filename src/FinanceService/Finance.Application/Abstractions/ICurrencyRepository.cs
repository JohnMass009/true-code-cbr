using Finance.Domain.Entities;

namespace Finance.Application.Abstractions;

public interface ICurrencyRepository
{
    Task<IReadOnlyList<Currency>> GetAllAsync(CancellationToken ct);

    // Currencies that are in the given user's favorites.
    Task<IReadOnlyList<Currency>> GetForUserAsync(Guid userId, CancellationToken ct);

    // Subset of `codes` that actually exist in currency — for PUT validation.
    Task<IReadOnlyList<string>> GetExistingCodesAsync(
        IReadOnlyCollection<string> codes, CancellationToken ct);
}
