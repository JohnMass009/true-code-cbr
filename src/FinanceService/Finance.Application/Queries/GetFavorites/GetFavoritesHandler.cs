using Finance.Application.Abstractions;
using Finance.Application.Common;

namespace Finance.Application.Queries.GetFavorites;

public sealed class GetFavoritesHandler(IFavoritesRepository repository)
    : IRequestHandler<GetFavoritesQuery, IReadOnlyList<string>>
{
    public async Task<IReadOnlyList<string>> Handle(
        GetFavoritesQuery request, CancellationToken cancellationToken)
        => await repository.GetCodesAsync(request.UserId, cancellationToken);
}
