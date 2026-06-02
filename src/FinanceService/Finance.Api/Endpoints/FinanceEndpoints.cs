using System.Security.Claims;
using Finance.Application.Commands.SetFavorites;
using Finance.Application.Common;
using Finance.Application.Queries.GetAllRates;
using Finance.Application.Queries.GetFavorites;
using Finance.Application.Queries.GetUserRates;

namespace Finance.Api.Endpoints;

public static class FinanceEndpoints
{
    public static void MapFinanceEndpoints(this IEndpointRouteBuilder app)
    {
        // All finance endpoints require auth (consistency); userId comes from JWT.
        var group = app.MapGroup("/v1/finance").RequireAuthorization();

        group.MapGet("/rates", GetAllRates);
        group.MapGet("/rates/me", GetUserRates);
        group.MapGet("/favorites", GetFavorites);
        group.MapPut("/favorites", SetFavorites);
    }

    private static async Task<IResult> GetAllRates(
        IRequestHandler<GetAllRatesQuery, IReadOnlyList<RateDto>> handler, CancellationToken ct)
        => Results.Ok(await handler.Handle(new GetAllRatesQuery(), ct));

    private static async Task<IResult> GetUserRates(
        HttpContext http,
        IRequestHandler<GetUserRatesQuery, IReadOnlyList<RateDto>> handler,
        CancellationToken ct)
    {
        var userId = GetUserId(http);
        return Results.Ok(await handler.Handle(new GetUserRatesQuery(userId), ct));
    }

    private static async Task<IResult> GetFavorites(
        HttpContext http,
        IRequestHandler<GetFavoritesQuery, IReadOnlyList<string>> handler,
        CancellationToken ct)
    {
        var userId = GetUserId(http);
        var codes = await handler.Handle(new GetFavoritesQuery(userId), ct);
        return Results.Ok(new FavoritesResponse(codes));
    }

    private static async Task<IResult> SetFavorites(
        FavoritesRequest request,
        HttpContext http,
        IRequestHandler<SetFavoritesCommand, Result<IReadOnlyList<string>>> handler,
        CancellationToken ct)
    {
        var userId = GetUserId(http);
        var result = await handler.Handle(new SetFavoritesCommand(userId, request.Codes ?? []), ct);
        if (result.IsFailure)
            return Results.Problem(
                title: "Unknown currency codes",
                detail: result.Error!.Message,
                statusCode: StatusCodes.Status400BadRequest);

        return Results.Ok(new FavoritesResponse(result.Value!));
    }

    private static Guid GetUserId(HttpContext http)
    {
        // JwtBearer maps "sub" to NameIdentifier by default; fall back to "sub".
        var raw = http.User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? http.User.FindFirstValue("sub");
        return Guid.Parse(raw!);
    }
}

public sealed record FavoritesRequest(IReadOnlyList<string>? Codes);
public sealed record FavoritesResponse(IReadOnlyList<string> Codes);
