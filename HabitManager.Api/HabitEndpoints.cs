using System.Security.Claims;
using HabitManager.Application;
using HabitManager.Shared;

namespace HabitManager.Api;

public static class HabitEndpoints
{
    public static void MapHabitEndpoints(this IEndpointRouteBuilder app)
    {
        // RequireAuthorization: visi šie endpointi prasa derīgu tokenu (citādi 401)
        var habits = app.MapGroup("/api/habits").RequireAuthorization();

        // Lietotāja id vairs nenāk no X-User-Id galvenes, bet no tokena (ClaimsPrincipal user).
        // Tāpēc lietotājs var saņemt tikai savus datus.

        habits.MapGet("/", async (ClaimsPrincipal user, HabitService service, bool includeArchived = false) =>
            Results.Ok(await service.GetAllAsync(user.UserId(), includeArchived)));

        habits.MapGet("/{id:guid}", async (ClaimsPrincipal user, Guid id, HabitService service) =>
            Results.Ok(await service.GetAsync(user.UserId(), id)));

        habits.MapPost("/", async (ClaimsPrincipal user, CreateHabitRequest request, HabitService service) =>
        {
            var created = await service.CreateAsync(user.UserId(), request);
            return Results.Created($"/api/habits/{created.Id}", created);
        });

        habits.MapPut("/{id:guid}", async (ClaimsPrincipal user, Guid id, UpdateHabitRequest request, HabitService service) =>
            Results.Ok(await service.UpdateAsync(user.UserId(), id, request)));

        habits.MapPost("/{id:guid}/archive", async (ClaimsPrincipal user, Guid id, HabitService service) =>
            Results.Ok(await service.ArchiveAsync(user.UserId(), id)));
            
        habits.MapPost("/{id:guid}/restore", async (ClaimsPrincipal user, Guid id, HabitService service) =>
            Results.Ok(await service.RestoreAsync(user.UserId(), id)));

        habits.MapGet("/{id:guid}/completions", async (ClaimsPrincipal user, Guid id, HabitService service) =>
            Results.Ok(await service.GetCompletionsAsync(user.UserId(), id)));

        habits.MapPost("/{id:guid}/completions", async (ClaimsPrincipal user, Guid id,
                                                        MarkHabitCompletedRequest? request, HabitService service) =>
        {
            var completion = await service.CompleteAsync(user.UserId(), id, request?.Date);
            return Results.Created($"/api/habits/{id}/completions", completion);
        });
    }

    // Izņem lietotāja id no tokena ("uid" claim, ko ieliek TokenService)
    private static string UserId(this ClaimsPrincipal user)
        => user.FindFirst("uid")?.Value
           ?? throw new UnauthorizedAccessException("Tokenā nav lietotāja id.");
}