using Finance.Application.Abstractions;
using Finance.Application.Common;
using Finance.Domain;

namespace Finance.Application.Queries.GetAllRates;

public sealed class GetAllRatesHandler(ICurrencyRepository repository)
    : IRequestHandler<GetAllRatesQuery, IReadOnlyList<RateDto>>
{
    public async Task<IReadOnlyList<RateDto>> Handle(
        GetAllRatesQuery request, CancellationToken cancellationToken)
    {
        var currencies = await repository.GetAllAsync(cancellationToken);
        return currencies
            .Select(c => new RateDto(c.Code, c.Name, Rate.Normalize(c.Rate, c.Nominal).Value, c.UpdatedAt))
            .ToList();
    }
}
