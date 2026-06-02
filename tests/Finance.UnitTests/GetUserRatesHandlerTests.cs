using FluentAssertions;
using Finance.Application.Abstractions;
using Finance.Application.Queries.GetUserRates;
using Finance.Domain.Entities;
using Moq;

namespace Finance.UnitTests;

public class GetUserRatesHandlerTests
{
    private readonly Mock<ICurrencyRepository> _repo = new();

    [Fact]
    public async Task GetUserRatesHandler_ReturnsOnlyFavorites()
    {
        var userId = Guid.NewGuid();
        _repo.Setup(r => r.GetForUserAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Currency>
            {
                new() { Id = 1, Code = "USD", Name = "Доллар США", Nominal = 1, Rate = 90.5m, UpdatedAt = DateTime.UtcNow },
                new() { Id = 2, Code = "JPY", Name = "Иена", Nominal = 100, Rate = 65.0m, UpdatedAt = DateTime.UtcNow },
            });

        var result = await new GetUserRatesHandler(_repo.Object).Handle(new GetUserRatesQuery(userId), default);

        result.Should().HaveCount(2);
        result.Single(r => r.Code == "USD").Rate.Should().Be(90.5m);
        // JPY normalized: 65.0 / 100
        result.Single(r => r.Code == "JPY").Rate.Should().Be(0.65m);
    }

    [Fact]
    public async Task GetUserRatesHandler_EmptyFavorites_ReturnsEmpty()
    {
        var userId = Guid.NewGuid();
        _repo.Setup(r => r.GetForUserAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Currency>());

        var result = await new GetUserRatesHandler(_repo.Object).Handle(new GetUserRatesQuery(userId), default);

        result.Should().BeEmpty();
    }
}
