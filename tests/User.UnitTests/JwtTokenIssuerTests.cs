using System.IdentityModel.Tokens.Jwt;
using FluentAssertions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using User.Infrastructure.Auth;
using JwtConstants = User.Infrastructure.Auth.JwtConstants;

namespace User.UnitTests;

public class JwtTokenIssuerTests
{
    [Fact]
    public void JwtTokenIssuer_Issue_ContainsExpectedClaims()
    {
        var now = DateTimeOffset.Parse("2026-06-01T10:00:00Z");
        var clock = new FakeTimeProvider(now);
        var options = Options.Create(new JwtOptions
        {
            Secret = "test-secret-32-bytes-minimum-padding-padding",
        });
        var issuer = new JwtTokenIssuer(options, clock);
        var userId = Guid.NewGuid();

        var token = issuer.Issue(userId, "alice");

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
        jwt.Issuer.Should().Be(JwtConstants.Issuer);
        jwt.Audiences.Should().Contain(JwtConstants.Audience);
        jwt.Claims.Should().Contain(c => c.Type == "sub" && c.Value == userId.ToString());
        jwt.Claims.Should().Contain(c => c.Type == "name" && c.Value == "alice");
        jwt.ValidTo.Should().Be(now.UtcDateTime.AddSeconds(JwtConstants.TokenLifetimeSeconds));
    }
}
