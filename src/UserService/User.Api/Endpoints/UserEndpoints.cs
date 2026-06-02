using System.Text.Json.Serialization;
using User.Application.Commands.Login;
using User.Application.Commands.Logout;
using User.Application.Commands.RegisterUser;
using User.Application.Common;
using User.Infrastructure.Auth;

namespace User.Api.Endpoints;

public static class UserEndpoints
{
    public static void MapUserEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/v1/users");

        group.MapPost("/register", Register).AllowAnonymous();
        group.MapPost("/login", Login).AllowAnonymous();
        group.MapPost("/logout", Logout).RequireAuthorization();
    }

    private static async Task<IResult> Register(
        RegisterRequest request,
        IRequestHandler<RegisterUserCommand, Result<RegisterUserResult>> handler,
        CancellationToken ct)
    {
        var result = await handler.Handle(new RegisterUserCommand(request.Name, request.Password), ct);
        if (result.IsFailure)
            return Results.Problem(
                title: "Username already taken",
                detail: result.Error!.Message,
                statusCode: StatusCodes.Status409Conflict);

        var value = result.Value!;
        return Results.Created(
            $"/v1/users/{value.Id}", new RegisterResponse(value.Id, value.Name));
    }

    private static async Task<IResult> Login(
        LoginRequest request,
        IRequestHandler<LoginCommand, Result<string>> handler,
        CancellationToken ct)
    {
        var result = await handler.Handle(new LoginCommand(request.Name, request.Password), ct);
        if (result.IsFailure)
            return Results.Problem(
                title: "Invalid credentials",
                statusCode: StatusCodes.Status401Unauthorized);

        return Results.Ok(new TokenResponse(
            result.Value!, "Bearer", JwtConstants.TokenLifetimeSeconds));
    }

    private static async Task<IResult> Logout(
        IRequestHandler<LogoutCommand, Result> handler, CancellationToken ct)
    {
        await handler.Handle(new LogoutCommand(), ct);
        return Results.Ok(new { message = "Token is stateless; discard it on the client." });
    }
}

public sealed record RegisterRequest(string Name, string Password);
public sealed record LoginRequest(string Name, string Password);
public sealed record RegisterResponse(Guid Id, string Name);

public sealed record TokenResponse(
    [property: JsonPropertyName("access_token")] string AccessToken,
    [property: JsonPropertyName("token_type")] string TokenType,
    [property: JsonPropertyName("expires_in")] int ExpiresIn);
