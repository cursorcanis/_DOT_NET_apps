using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlTypes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using RecipeBox.Web.Domain;

namespace RecipeBox.Web.Data;

/// <summary>
/// Brings the local database up to date on startup: applies EF Core migrations (creating the
/// LocalDB database the first time), creates a demo user, seeds sample recipes and backfills
/// any missing embeddings. It is idempotent, so it is safe on every run.
/// </summary>
public static class DatabaseInitializer
{
    public const string DemoEmail = "demo@recipebox.local";
    public const string DemoPassword = "Demo!Passw0rd";

    public static async Task InitializeAsync(IServiceProvider services, CancellationToken ct = default)
    {
        await using var scope = services.CreateAsyncScope();
        var sp = scope.ServiceProvider;
        var logger = sp.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(DatabaseInitializer));
        var db = sp.GetRequiredService<ApplicationDbContext>();

        await db.Database.MigrateAsync(ct);

        var demoUserId = await EnsureDemoUserAsync(sp.GetRequiredService<UserManager<ApplicationUser>>());

        if (!await db.Recipes.IgnoreQueryFilters().AnyAsync(ct))
        {
            var now = TimeProvider.System.GetUtcNow();
            var recipes = SeedData.Recipes();
            for (var i = 0; i < recipes.Count; i++)
            {
                recipes[i].AuthorId = demoUserId;
                recipes[i].CreatedAt = recipes[i].UpdatedAt = now.AddHours(-i);
            }
            db.Recipes.AddRange(recipes);
            await db.SaveChangesAsync(ct);
            logger.LogInformation("Seeded {Count} recipes", recipes.Count);
        }

        // Backfill: any recipe without an embedding gets one (e.g. after swapping generators).
        var embedder = sp.GetRequiredService<IEmbeddingGenerator<string, Embedding<float>>>();
        var missing = await db.Recipes.IgnoreQueryFilters().Where(r => r.Embedding == null).ToListAsync(ct);
        if (missing.Count > 0)
        {
            var vectors = await embedder.GenerateAsync(missing.Select(r => r.EmbeddingText), cancellationToken: ct);
            foreach (var (recipe, vector) in missing.Zip(vectors))
            {
                recipe.Embedding = new SqlVector<float>(vector.Vector);
            }
            await db.SaveChangesAsync(ct);
            logger.LogInformation("Generated embeddings for {Count} recipes", missing.Count);
        }
    }

    private static async Task<string> EnsureDemoUserAsync(UserManager<ApplicationUser> users)
    {
        if (await users.FindByEmailAsync(DemoEmail) is { } existing) return existing.Id;

        var user = new ApplicationUser { UserName = DemoEmail, Email = DemoEmail, EmailConfirmed = true };
        var result = await users.CreateAsync(user, DemoPassword);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException("Could not create demo user: " +
                string.Join("; ", result.Errors.Select(e => e.Description)));
        }
        return user.Id;
    }
}
