using FluentAssertions;
using Finance.Application.Abstractions;
using Finance.Application.Commands.SetFavorites;
using Finance.Application.Errors;
using Moq;

namespace Finance.UnitTests;

public class SetFavoritesHandlerTests
{
    private readonly Mock<ICurrencyRepository> _currency = new();
    private readonly Mock<IFavoritesRepository> _favorites = new();

    private SetFavoritesHandler CreateSut() => new(_currency.Object, _favorites.Object);

    [Fact]
    public async Task SetFavoritesHandler_ValidCodes_Replaces()
    {
        var userId = Guid.NewGuid();
        var codes = new[] { "USD", "EUR" };
        _currency.Setup(r => r.GetExistingCodesAsync(It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(codes);

        var result = await CreateSut().Handle(new SetFavoritesCommand(userId, codes), default);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeEquivalentTo(codes);
        _favorites.Verify(f => f.ReplaceAsync(userId,
            It.Is<IReadOnlyCollection<string>>(c => c.Contains("USD") && c.Contains("EUR")),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SetFavoritesHandler_UnknownCode_ReturnsError()
    {
        var userId = Guid.NewGuid();
        // Only USD exists; EUR is unknown.
        _currency.Setup(r => r.GetExistingCodesAsync(It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { "USD" });

        var result = await CreateSut().Handle(new SetFavoritesCommand(userId, new[] { "USD", "EUR" }), default);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().BeOfType<UnknownCurrencyCodeError>();
        ((UnknownCurrencyCodeError)result.Error!).Codes.Should().Contain("EUR");
        _favorites.Verify(f => f.ReplaceAsync(It.IsAny<Guid>(),
            It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
