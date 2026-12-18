using HabitManager.Shared;
using Microsoft.AspNetCore.Mvc;

namespace HabitManager.Api;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        // Vienīgais endpoints bez tokena: pieteikšanās
        app.MapPost("/api/auth/login", ([FromBody] LoginRequest request, [FromServices] JwtSettings jwt) =>
        {
            var userId = UserStore.Validate(request.Username, request.Password);
            if (userId is null)
                return Results.Problem(detail: "Nepareizs lietotājvārds vai parole.",
                                       statusCode: StatusCodes.Status401Unauthorized);

            var (token, expiresAt) = TokenService.Create(userId, jwt);
            return Results.Ok(new LoginResponse { Token = token, UserId = userId, ExpiresAt = expiresAt });
        }).AllowAnonymous();
    }
}