using Microsoft.Data.SqlTypes;

namespace RecipeBox.Web.Domain;

public enum Difficulty { Easy, Medium, Hard }

/// <summary>
/// The aggregate the whole app revolves around. Storage highlights (see ApplicationDbContext):
/// <list type="bullet">
/// <item><see cref="Ingredients"/> is an EF Core complex collection stored in a SQL Server 2025 native <c>json</c> column.</item>
/// <item><see cref="Steps"/>/<see cref="Tags"/> are primitive collections, also JSON.</item>
/// <item><see cref="Embedding"/> is a SQL Server 2025 <c>vector(256)</c> column, queried with <c>VECTOR_DISTANCE</c>.</item>
/// <item><see cref="IsDeleted"/> drives a named global query filter (soft delete).</item>
/// </list>
/// </summary>
public class Recipe
{
    public const int EmbeddingDimensions = 256;

    public int Id { get; set; }

    // C# 14 `field` keyword: normalise input without declaring a backing field by hand.
    public required string Title
    {
        get;
        set => field = value.Trim();
    }

    public string Summary
    {
        get;
        set => field = value.Trim();
    } = "";

    public string Cuisine
    {
        get;
        set => field = value.Trim();
    } = "";

    public Difficulty Difficulty { get; set; }
    public int PrepMinutes { get; set; }
    public int CookMinutes { get; set; }
    public int Servings { get; set; } = 4;

    public List<Ingredient> Ingredients { get; set; } = [];
    public List<string> Steps { get; set; } = [];
    public List<string> Tags { get; set; } = [];

    public SqlVector<float>? Embedding { get; set; }

    public string? AuthorId { get; set; }
    public int ViewCount { get; set; }
    public bool IsDeleted { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

/// <summary>A value object owned by a recipe; mapped as an EF Core complex type inside a JSON column.</summary>
public sealed record Ingredient
{
    public required string Name { get; init; }
    public decimal? Quantity { get; init; }
    public string? Unit { get; init; }
}
