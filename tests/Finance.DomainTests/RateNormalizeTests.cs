using FluentAssertions;
using Finance.Domain;

namespace Finance.DomainTests;

public class RateNormalizeTests
{
    [Fact]
    public void Normalize_USD_ReturnsRateAsIs()
        => Rate.Normalize(90.5m, 1).Value.Should().Be(90.5m);

    [Fact]
    public void Normalize_JPY_DividesByNominal()
        => Rate.Normalize(65.0m, 100).Value.Should().Be(0.65m);

    [Fact]
    public void Normalize_KZT_DividesByNominal()
        => Rate.Normalize(20.0m, 100).Value.Should().Be(0.2m);

    [Fact]
    public void Normalize_NominalZero_Throws()
    {
        var act = () => Rate.Normalize(10m, 0);
        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void Normalize_NominalNegative_Throws()
    {
        var act = () => Rate.Normalize(10m, -1);
        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void Normalize_RateNegative_Throws()
    {
        var act = () => Rate.Normalize(-1m, 1);
        act.Should().Throw<ArgumentOutOfRangeException>();
    }
}
