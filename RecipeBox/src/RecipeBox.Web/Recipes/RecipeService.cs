using System.Diagnostics;
using Microsoft.Data.SqlClient;
using Microsoft.Data.SqlTypes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Caching.Hybrid;
using RecipeBox.Web.Data;
using RecipeBox.Web.Domain;

namespace RecipeBox.Web.Recipes;

/// <summary>
/// All recipe reads and writes go through here, for both the Blazor UI and the Minimal API.
/// It uses <see cref="IDbContextFactory{TContext}"/> (one short-lived context per operation)
/// because Blazor Server circuits are long-lived, and a scoped DbContext would be shared
/// across concurrent UI events.
/// </summary>
public sealed class RecipeService(
    IDbContextFactory<ApplicationDbContext> dbFactory,
    IEmbeddingGenerator<string, Embedding<float>> embedder,
    HybridCache cache,
    ActivityFeed feed,
    TimeProvider clock)
{
    public static readonly ActivitySource Telemetry = new("RecipeBox");

    private const string CacheTag = "recipes";

    /// <summary>Cosine distance above which a vector-search hit is treated as unrelated.</summary>
    internal const double MaxSearchDistance = 0.92;

    // ---- Queries ------------------------------------------------------------------------------

    public async Task<IReadOnlyList<RecipeSummaryDto>> SearchAsync(RecipeQuery query, CancellationToken ct = default)
    {
        using var span = Telemetry.StartActivity("recipes.search");
        span?.SetTag("recipes.search.text", query.Text);

        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var recipes = db.Recipes.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Tag))
        {
            var tag = query.Tag.Trim().ToLowerInvariant();
            recipes = recipes.Where(r => r.Tags.Contains(tag));            // translated to OPENJSON
        }
        if (!string.IsNullOrWhiteSpace(query.Cuisine))
        {
            recipes = recipes.Where(r => r.Cuisine == query.Cuisine);
        }

        var take = Math.Clamp(query.Take, 1, 100);

        if (string.IsNullOrWhiteSpace(query.Text))
        {
            return await recipes
                .OrderByDescending(r => r.UpdatedAt)
                .Take(take)
                .Select(r => new RecipeSummaryDto(r.Id, r.Title, r.Summary, r.Cuisine, r.Difficulty,
                    r.PrepMinutes + r.CookMinutes, r.Tags, null))
                .ToListAsync(ct);
        }

        // Semantic search: embed the query text, then let SQL Server 2025 rank rows with
        // VECTOR_DISTANCE('cosine', ...) over the native vector column.
        var probe = await EmbedAsync(query.Text, ct);
        var hits = await recipes
            .Where(r => r.Embedding != null)
            .Select(r => new
            {
                Recipe = new RecipeSummaryDto(r.Id, r.Title, r.Summary, r.Cuisine, r.Difficulty,
                    r.PrepMinutes + r.CookMinutes, r.Tags, null),
                Distance = EF.Functions.VectorDistance("cosine", r.Embedding!.Value, probe),
            })
            .Where(x => x.Distance < MaxSearchDistance)
            .OrderBy(x => x.Distance)
            .Take(take)
            .ToListAsync(ct);

        return [.. hits.Select(h => h.Recipe with { Match = Math.Round(1 - h.Distance, 3) })];
    }

    public async Task<RecipeDto?> GetAsync(int id, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);

        // .NET 10 LINQ LeftJoin operator, translated by EF Core to a SQL LEFT JOIN.
        var row = await db.Recipes.AsNoTracking()
            .Where(r => r.Id == id)
            .LeftJoin(db.Users, r => r.AuthorId, u => u.Id, (r, u) => new { Recipe = r, AuthorName = u == null ? null : u.UserName })
            .FirstOrDefaultAsync(ct);

        return row is null ? null : ToDto(row.Recipe, row.AuthorName);
    }

    /// <summary>"More like this": nearest neighbours of the recipe's own embedding. Cached with HybridCache.</summary>
    public async Task<IReadOnlyList<RecipeSummaryDto>> SimilarAsync(int id, int take = 4, CancellationToken ct = default)
    {
        return await cache.GetOrCreateAsync(
            $"recipes:similar:{id}:{take}",
            async token =>
            {
                await using var db = await dbFactory.CreateDbContextAsync(token);
                var source = await db.Recipes.AsNoTracking()
                    .Where(r => r.Id == id)
                    .Select(r => r.Embedding)
                    .FirstOrDefaultAsync(token);
                if (source is null) return (IReadOnlyList<RecipeSummaryDto>)[];

                var hits = await db.Recipes.AsNoTracking()
                    .Where(r => r.Id != id && r.Embedding != null)
                    .Select(r => new
                    {
                        Recipe = new RecipeSummaryDto(r.Id, r.Title, r.Summary, r.Cuisine, r.Difficulty,
                            r.PrepMinutes + r.CookMinutes, r.Tags, null),
                        Distance = EF.Functions.VectorDistance("cosine", r.Embedding!.Value, source.Value),
                    })
                    .OrderBy(x => x.Distance)
                    .Take(take)
                    .ToListAsync(token);
                return [.. hits.Select(h => h.Recipe with { Match = Math.Round(1 - h.Distance, 3) })];
            },
            tags: [CacheTag],
            cancellationToken: ct);
    }

    public async Task<RecipeStats> GetStatsAsync(CancellationToken ct = default)
    {
        return await cache.GetOrCreateAsync(
            "recipes:stats",
            async token =>
            {
                await using var db = await dbFactory.CreateDbContextAsync(token);
                var count = await db.Recipes.CountAsync(token);
                var cuisines = await db.Recipes.Select(r => r.Cuisine).Distinct().CountAsync(token);
                var avgMinutes = count == 0 ? 0 : await db.Recipes.AverageAsync(r => r.PrepMinutes + r.CookMinutes, token);

                // Aggregating inside a JSON array column. EF can't translate GroupBy over a
                // SelectMany'd primitive collection, so this drops to SQL: SqlQuery<T> maps raw
                // SQL to an unmapped type, and the interpolated string is still parameterized.
                const int maxTags = 12;
                var topTags = await db.Database.SqlQuery<TagCount>($"""
                    SELECT TOP ({maxTags}) t.[value] AS [Tag], COUNT(*) AS [Count]
                    FROM [Recipes] AS r
                    CROSS APPLY OPENJSON(r.[Tags]) AS t
                    WHERE r.[IsDeleted] = 0
                    GROUP BY t.[value]
                    ORDER BY COUNT(*) DESC, t.[value]
                    """).ToListAsync(token);

                return new RecipeStats(count, cuisines, Math.Round(avgMinutes, 1), topTags);
            },
            new HybridCacheEntryOptions { Expiration = TimeSpan.FromMinutes(5) },
            tags: [CacheTag],
            cancellationToken: ct);
    }

    public async Task<IReadOnlyList<string>> GetCuisinesAsync(CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.Recipes.Select(r => r.Cuisine).Distinct().OrderBy(c => c).ToListAsync(ct);
    }

    /// <summary>The caller's soft-deleted recipes. Shows switching off one named query filter.</summary>
    public async Task<IReadOnlyList<RecipeSummaryDto>> GetTrashAsync(string userId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.Recipes.AsNoTracking()
            .IgnoreQueryFilters([ApplicationDbContext.SoftDeleteFilter])
            .Where(r => r.IsDeleted && r.AuthorId == userId)
            .OrderByDescending(r => r.UpdatedAt)
            .Select(r => new RecipeSummaryDto(r.Id, r.Title, r.Summary, r.Cuisine, r.Difficulty,
                r.PrepMinutes + r.CookMinutes, r.Tags, null))
            .ToListAsync(ct);
    }

    // ---- Commands -----------------------------------------------------------------------------

    public async Task<SaveOutcome> CreateAsync(RecipeInput input, string userId, CancellationToken ct = default)
    {
        using var span = Telemetry.StartActivity("recipes.create");
        await using var db = await dbFactory.CreateDbContextAsync(ct);

        if (await TitleTakenAsync(db, input.Title, exceptId: null, ct))
        {
            return new DuplicateTitle(input.Title.Trim());
        }

        var now = clock.GetUtcNow();
        var recipe = new Recipe { Title = input.Title, AuthorId = userId, CreatedAt = now, UpdatedAt = now };
        Apply(recipe, input);
        recipe.Embedding = await EmbedAsync(recipe.EmbeddingText, ct);
        db.Recipes.Add(recipe);

        if (!await TrySaveAsync(db, ct))
        {
            return new DuplicateTitle(recipe.Title);
        }

        await AfterWriteAsync(ActivityKind.Created, recipe, userId, ct);
        return new Saved((await GetAsync(recipe.Id, ct))!);
    }

    public async Task<SaveOutcome> UpdateAsync(int id, RecipeInput input, string userId, CancellationToken ct = default)
    {
        using var span = Telemetry.StartActivity("recipes.update");
        await using var db = await dbFactory.CreateDbContextAsync(ct);

        var recipe = await db.Recipes.FirstOrDefaultAsync(r => r.Id == id, ct);
        if (recipe is null) return new RecipeNotFound(id);
        if (recipe.AuthorId != userId) return new NotOwner(id);
        if (await TitleTakenAsync(db, input.Title, exceptId: id, ct)) return new DuplicateTitle(input.Title.Trim());

        recipe.Title = input.Title;
        Apply(recipe, input);
        recipe.Embedding = await EmbedAsync(recipe.EmbeddingText, ct);
        recipe.UpdatedAt = clock.GetUtcNow();

        if (!await TrySaveAsync(db, ct))
        {
            return new DuplicateTitle(recipe.Title);
        }

        await AfterWriteAsync(ActivityKind.Updated, recipe, userId, ct);
        return new Saved((await GetAsync(id, ct))!);
    }

    public async Task<DeleteOutcome> DeleteAsync(int id, string userId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var owner = await db.Recipes.Where(r => r.Id == id).Select(r => new { r.AuthorId, r.Title }).FirstOrDefaultAsync(ct);
        if (owner is null) return new RecipeNotFound(id);
        if (owner.AuthorId != userId) return new NotOwner(id);

        // Soft delete as a single set-based UPDATE (no entity is loaded).
        var now = clock.GetUtcNow();
        await db.Recipes.Where(r => r.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.IsDeleted, true).SetProperty(r => r.UpdatedAt, now), ct);

        await cache.RemoveByTagAsync(CacheTag, ct);
        feed.Publish(new RecipeActivity(ActivityKind.Deleted, id, owner.Title, await UserNameAsync(db, userId, ct), now));
        return new Deleted(id);
    }

    public async Task<SaveOutcome> RestoreAsync(int id, string userId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var recipe = await db.Recipes.IgnoreQueryFilters([ApplicationDbContext.SoftDeleteFilter])
            .FirstOrDefaultAsync(r => r.Id == id && r.IsDeleted, ct);
        if (recipe is null) return new RecipeNotFound(id);
        if (recipe.AuthorId != userId) return new NotOwner(id);
        if (await TitleTakenAsync(db, recipe.Title, exceptId: id, ct)) return new DuplicateTitle(recipe.Title);

        recipe.IsDeleted = false;
        recipe.UpdatedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(ct);
        await AfterWriteAsync(ActivityKind.Created, recipe, userId, ct);
        return new Saved((await GetAsync(id, ct))!);
    }

    public async Task RecordViewAsync(int id, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);

        // EF Core 10: ExecuteUpdateAsync accepts a regular (statement) lambda, so setters can be
        // added conditionally. Here it's a single atomic `SET ViewCount = ViewCount + 1`.
        var affected = await db.Recipes.Where(r => r.Id == id)
            .ExecuteUpdateAsync(setters =>
            {
                setters.SetProperty(r => r.ViewCount, r => r.ViewCount + 1);
            }, ct);

        if (affected > 0)
        {
            var title = await db.Recipes.Where(r => r.Id == id).Select(r => r.Title).FirstAsync(ct);
            feed.Publish(new RecipeActivity(ActivityKind.Viewed, id, title, null, clock.GetUtcNow()));
        }
    }

    // ---- Helpers ------------------------------------------------------------------------------

    internal async Task<SqlVector<float>> EmbedAsync(string text, CancellationToken ct)
    {
        using var span = Telemetry.StartActivity("recipes.embed");
        var vector = await embedder.GenerateVectorAsync(text, cancellationToken: ct);
        return new SqlVector<float>(vector);
    }

    private static void Apply(Recipe recipe, RecipeInput input)
    {
        recipe.Summary = input.Summary;
        recipe.Cuisine = input.Cuisine;
        recipe.Difficulty = input.Difficulty;
        recipe.PrepMinutes = input.PrepMinutes;
        recipe.CookMinutes = input.CookMinutes;
        recipe.Servings = input.Servings;
        recipe.Ingredients =
        [
            .. input.Ingredients
                .Where(i => !string.IsNullOrWhiteSpace(i.Name))
                .Select(i => new Ingredient { Name = i.Name.Trim(), Quantity = i.Quantity, Unit = i.Unit?.Trim() is { Length: > 0 } u ? u : null })
        ];
        recipe.Steps = [.. input.Steps.Select(s => s.Trim()).Where(s => s.Length > 0)];
        recipe.Tags = [.. input.Tags.Select(t => t.Trim().ToLowerInvariant()).Where(t => t.Length > 0).Distinct()];
    }

    private static Task<bool> TitleTakenAsync(ApplicationDbContext db, string title, int? exceptId, CancellationToken ct)
    {
        var normalized = title.Trim();
        return db.Recipes.AnyAsync(r => r.Title == normalized && r.Id != exceptId, ct);
    }

    /// <summary>Saves, translating a unique-index race (SQL errors 2601/2627) into <c>false</c>.</summary>
    private static async Task<bool> TrySaveAsync(ApplicationDbContext db, CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return false;
        }
    }

    private async Task AfterWriteAsync(ActivityKind kind, Recipe recipe, string userId, CancellationToken ct)
    {
        await cache.RemoveByTagAsync(CacheTag, ct);
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        feed.Publish(new RecipeActivity(kind, recipe.Id, recipe.Title, await UserNameAsync(db, userId, ct), clock.GetUtcNow()));
    }

    private static Task<string?> UserNameAsync(ApplicationDbContext db, string userId, CancellationToken ct) =>
        db.Users.Where(u => u.Id == userId).Select(u => u.UserName).FirstOrDefaultAsync(ct);

    internal static RecipeDto ToDto(Recipe r, string? authorName) => new(
        r.Id, r.Title, r.Summary, r.Cuisine, r.Difficulty, r.PrepMinutes, r.CookMinutes, r.Servings,
        r.Ingredients, r.Steps, r.Tags, r.AuthorId, authorName, r.ViewCount, r.CreatedAt, r.UpdatedAt);
}
