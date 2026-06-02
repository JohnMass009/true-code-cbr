using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;

namespace Smoke;

// Single happy-path integration test. Two WebApplicationFactories share one JWT
// secret (token issued by User, accepted by Finance) and one Postgres
// (migrated by `make test` -> postgres + migrator). Currency is seeded here.
public class HappyPathSmokeTests : IAsyncLifetime
{
    private const string JwtSecretFallback = "test-secret-32-bytes-minimum-padding-padding";
    private const string ConnStrFallback =
        "Host=localhost;Port=5432;Database=tzwork;Username=app;Password=changeme";

    private readonly string _jwtSecret =
        Environment.GetEnvironmentVariable("Jwt__Secret") ?? JwtSecretFallback;
    private readonly string _connStr =
        Environment.GetEnvironmentVariable("ConnectionStrings__Default") ?? ConnStrFallback;

    private WebApplicationFactory<User.Api.Program> _userApp = null!;
    private WebApplicationFactory<Finance.Api.Program> _financeApp = null!;
    private HttpClient _userClient = null!;
    private HttpClient _financeClient = null!;

    public async Task InitializeAsync()
    {
        _userApp = new WebApplicationFactory<User.Api.Program>()
            .WithWebHostBuilder(b => b
                .UseSetting("Jwt:Secret", _jwtSecret)
                .UseSetting("ConnectionStrings:Default", _connStr));
        _financeApp = new WebApplicationFactory<Finance.Api.Program>()
            .WithWebHostBuilder(b => b
                .UseSetting("Jwt:Secret", _jwtSecret)
                .UseSetting("ConnectionStrings:Default", _connStr));

        _userClient = _userApp.CreateClient();
        _financeClient = _financeApp.CreateClient();

        await SeedCurrencyAsync();
    }

    public async Task DisposeAsync()
    {
        _userClient.Dispose();
        _financeClient.Dispose();
        await _userApp.DisposeAsync();
        await _financeApp.DisposeAsync();
    }

    [Fact]
    public async Task RegisterLoginSetFavoritesGetRates_HappyPath()
    {
        // Underscore, not hyphen: username must match ^[a-zA-Z0-9_]+$.
        var username = $"alice_{Guid.NewGuid():N}";

        // 1. Register
        var reg = await _userClient.PostAsJsonAsync("/v1/users/register",
            new { name = username, password = "secret123" });
        reg.StatusCode.Should().Be(HttpStatusCode.Created);

        // 2. Login
        var login = await _userClient.PostAsJsonAsync("/v1/users/login",
            new { name = username, password = "secret123" });
        login.StatusCode.Should().Be(HttpStatusCode.OK);
        var token = (await login.Content.ReadFromJsonAsync<TokenResponse>())!.AccessToken;
        token.Should().NotBeNullOrEmpty();

        // 3. PUT favorites on Finance, using the User-issued token
        _financeClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);
        var put = await _financeClient.PutAsJsonAsync("/v1/finance/favorites",
            new { codes = new[] { "USD", "EUR" } });
        put.StatusCode.Should().Be(HttpStatusCode.OK);

        // 4. GET rates/me -> 2 entries
        var rates = await _financeClient.GetFromJsonAsync<RateDto[]>("/v1/finance/rates/me");
        rates.Should().HaveCount(2);
        rates.Should().Contain(r => r.Code == "USD");
        rates.Should().Contain(r => r.Code == "EUR");
    }

    private async Task SeedCurrencyAsync()
    {
        await using var conn = new NpgsqlConnection(_connStr);
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            INSERT INTO currency (code, name, nominal, rate, updated_at)
            VALUES ('USD', 'Доллар США', 1, 90.5, NOW()),
                   ('EUR', 'Евро', 1, 98.7, NOW())
            ON CONFLICT (code) DO NOTHING;";
        await cmd.ExecuteNonQueryAsync();
    }

    private sealed record TokenResponse(
        [property: JsonPropertyName("access_token")] string AccessToken);

    private sealed record RateDto(string Code, string Name, decimal Rate);
}
