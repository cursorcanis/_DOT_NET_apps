using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using RecipeBox.Web.Domain;

namespace RecipeBox.Web.Recipes;

/// <summary>
/// The JSON API. It uses route groups, TypedResults (so OpenAPI learns every response shape),
/// built-in validation (.NET 10 <c>AddValidation</c>) and Server-Sent Events (.NET 10).
/// Interactive docs: <c>/scalar</c>. OpenAPI 3.1 document: <c>/openapi/v1.json</c>.
/// </summary>
public static class RecipeEndpoints
{
    public static IEndpointRouteBuilder MapRecipeApi(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api").WithTags("Recipes");

        api.MapGet("/recipes", async (RecipeService recipes, string? q, string? tag, string? cuisine, int? take, CancellationToken ct) =>
                TypedResults.Ok(await recipes.SearchAsync(new RecipeQuery(q, tag, cuisine, take ?? 24), ct)))
            .WithName("SearchRecipes")
            .WithSummary("List or semantically search recipes")
            .WithDescription("Without `q` returns the newest recipes. With `q` ranks recipes by vector similarity " +
                             "(SQL Server 2025 `VECTOR_DISTANCE`) and includes a `match` score.");

        api.MapGet("/recipes/{id:int}", async Task<Results<Ok<RecipeDto>, NotFound>> (int id, RecipeService recipes, CancellationToken ct) =>
                await recipes.GetAsync(id, ct) is { } recipe ? TypedResults.Ok(recipe) : TypedResults.NotFound())
            .WithName("GetRecipe");

        api.MapGet("/recipes/{id:int}/similar", async (int id, RecipeService recipes, CancellationToken ct, int take = 4) =>
                TypedResults.Ok(await recipes.SimilarAsync(id, Math.Clamp(take, 1, 20), ct)))
            .WithName("SimilarRecipes")
            .WithSummary("Nearest neighbours by embedding (cached with HybridCache)");

        api.MapGet("/stats", async (RecipeService recipes, CancellationToken ct) => TypedResults.Ok(await recipes.GetStatsAsync(ct)))
            .WithName("GetStats");

        api.MapGet("/activity", (ActivityFeed feed, CancellationToken ct) =>
                TypedResults.ServerSentEvents(feed.SubscribeAsync(ct), eventType: "recipe"))
            .WithName("ActivityStream")
            .WithSummary("Live recipe activity as Server-Sent Events")
            .WithDescription("Try: `curl -N http://localhost:5027/api/activity`, then create or view a recipe.");

        // ---- Writes: cookie-authenticated (sign in through the UI, then call from /scalar) ----
        var writes = api.MapGroup("/recipes").RequireAuthorization();

        writes.MapPost("/", async (RecipeInput input, RecipeService recipes, ClaimsPrincipal user, CancellationToken ct) =>
                ToHttp(await recipes.CreateAsync(input, user.UserId, ct), created: true))
            .WithName("CreateRecipe");

        writes.MapPut("/{id:int}", async (int id, RecipeInput input, RecipeService recipes, ClaimsPrincipal user, CancellationToken ct) =>
                ToHttp(await recipes.UpdateAsync(id, input, user.UserId, ct), created: false))
            .WithName("UpdateRecipe");

        writes.MapDelete("/{id:int}", async Task<Results<NoContent, NotFound, ForbidHttpResult>> (int id, RecipeService recipes, ClaimsPrincipal user, CancellationToken ct) =>
                await recipes.DeleteAsync(id, user.UserId, ct) switch
                {
                    Deleted => TypedResults.NoContent(),
                    RecipeNotFound => TypedResults.NotFound(),
                    NotOwner => TypedResults.Forbid(),
                })
            .WithName("DeleteRecipe")
            .WithSummary("Soft-delete a recipe you own");

        writes.MapGet("/trash", async (RecipeService recipes, ClaimsPrincipal user, CancellationToken ct) =>
                TypedResults.Ok(await recipes.GetTrashAsync(user.UserId, ct)))
            .WithName("GetTrash")
            .WithSummary("Your soft-deleted recipes (one named query filter switched off)");

        writes.MapPost("/{id:int}/restore", async (int id, RecipeService recipes, ClaimsPrincipal user, CancellationToken ct) =>
                ToHttp(await recipes.RestoreAsync(id, user.UserId, ct), created: false))
            .WithName("RestoreRecipe");

        return app;
    }

    /// <summary>
    /// Maps the C# 15 union to HTTP. The switch has no `_` arm: if a new case is added to
    /// <see cref="SaveOutcome"/>, this stops compiling until the case is handled.
    /// </summary>
    private static Results<Created<RecipeDto>, Ok<RecipeDto>, NotFound, Conflict<ProblemDetails>, ForbidHttpResult> ToHttp(SaveOutcome outcome, bool created) =>
        outcome switch
        {
            Saved { Recipe: var r } when created => TypedResults.Created($"/api/recipes/{r.Id}", r),
            Saved { Recipe: var r } => TypedResults.Ok(r),
            RecipeNotFound => TypedResults.NotFound(),
            NotOwner => TypedResults.Forbid(),
            DuplicateTitle d => TypedResults.Conflict(new ProblemDetails
            {
                Title = "Duplicate title",
                Detail = $"A recipe called '{d.Title}' already exists.",
                Status = StatusCodes.Status409Conflict,
            }),
        };

    extension(ClaimsPrincipal user)
    {
        /// <summary>The Identity user id. Only valid on endpoints that require authorization.</summary>
        public string UserId => user.FindFirstValue(ClaimTypes.NameIdentifier)
                                ?? throw new InvalidOperationException("Endpoint requires an authenticated user.");
    }
}
