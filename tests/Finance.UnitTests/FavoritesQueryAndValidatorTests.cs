using FluentAssertions;
using Finance.Application.Abstractions;
using Finance.Application.Commands.SetFavorites;
using Finance.Application.Queries.GetFavorites;
using Moq;

namespace Finance.UnitTests;

public class GetFavoritesHandlerTests
{
    [Fact]
    public async Task GetFavoritesHandler_Empty_ReturnsEmptyList()
    {
        var userId = Guid.NewGuid();
        var repo = new Mock<IFavoritesRepository>();
        repo.Setup(r => r.GetCodesAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<string>());

        var result = await new GetFavoritesHandler(repo.Object).Handle(new GetFavoritesQuery(userId), default);

        result.Should().BeEmpty();
    }
}

public class SetFavoritesValidatorTests
{
    private readonly SetFavoritesValidator _validator = new();

    [Fact]
    public void SetFavoritesValidator_ValidCodes_Passes()
        => _validator.Validate(new SetFavoritesCommand(Guid.NewGuid(), new[] { "USD", "EUR" }))
            .IsValid.Should().BeTrue();

    [Fact]
    public void SetFavoritesValidator_EmptyList_Passes()
        // Empty set is a valid state (clear favorites).
        => _validator.Validate(new SetFavoritesCommand(Guid.NewGuid(), Array.Empty<string>()))
            .IsValid.Should().BeTrue();

    [Theory]
    [InlineData("US")]    // too short
    [InlineData("USDD")]  // too long
    [InlineData("")]      // empty
    public void SetFavoritesValidator_BadCode_Fails(string code)
        => _validator.Validate(new SetFavoritesCommand(Guid.NewGuid(), new[] { code }))
            .IsValid.Should().BeFalse();
}
