using Finance.Application.Abstractions;
using Finance.Application.Common;
using Finance.Domain;

namespace Finance.Application.Queries.GetUserRates;

public sealed class GetUserRatesHandler(ICurrencyRepository repository)
    : IRequestHandler<GetUserRatesQuery, IReadOnlyList<RateDto>>
{
    public async Task<IReadOnlyList<RateDto>> Handle(
        GetUserRatesQuery request, CancellationToken cancellationToken)
    {
        var currencies = await repository.GetForUserAsync(request.UserId, cancellationToken);
        return currencies
            .Select(c => new RateDto(c.Code, c.Name, Rate.Normalize(c.Rate, c.Nominal).Value, c.UpdatedAt))
            .ToList();
    }
}
