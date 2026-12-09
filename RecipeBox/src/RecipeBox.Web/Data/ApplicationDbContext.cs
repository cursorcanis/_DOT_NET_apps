using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using RecipeBox.Web.Domain;

namespace RecipeBox.Web.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    /// <summary>Name of the soft-delete filter, so a query can switch off just this one.</summary>
    public const string SoftDeleteFilter = "SoftDelete";

    public DbSet<Recipe> Recipes => Set<Recipe>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Recipe>(recipe =>
        {
            recipe.Property(r => r.Title).HasMaxLength(120);
            recipe.Property(r => r.Summary).HasMaxLength(500);
            recipe.Property(r => r.Cuisine).HasMaxLength(40);
            recipe.Property(r => r.Difficulty).HasConversion<string>().HasMaxLength(10);
            recipe.Property(r => r.AuthorId).HasMaxLength(450);

            // Titles are unique among live recipes; a soft-deleted title can be reused.
            recipe.HasIndex(r => r.Title).IsUnique().HasFilter("[IsDeleted] = 0");
            recipe.HasIndex(r => r.Cuisine);

            // EF Core 10+ complex collection mapped to a single JSON document per row.
            // At compatibility level 170 (SQL Server 2025) EF uses the native `json` type.
            recipe.ComplexCollection(r => r.Ingredients, ingredient =>
            {
                ingredient.ToJson();
            });

            // SQL Server 2025 native vector type; EF Core maps SqlVector<float> to it.
            recipe.Property(r => r.Embedding).HasColumnType($"vector({Recipe.EmbeddingDimensions})");

            // EF Core 10 named query filter. Callers can turn off this filter by name, and
            // any other filter added later stays on.
            recipe.HasQueryFilter(SoftDeleteFilter, r => !r.IsDeleted);
        });
    }
}
