using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Validation;
using RecipeBox.Web.Domain;

namespace RecipeBox.Web.Recipes;

// ---- Read models ---------------------------------------------------------------------------

public sealed record RecipeSummaryDto(
    int Id,
    string Title,
    string Summary,
    string Cuisine,
    Difficulty Difficulty,
    int TotalMinutes,
    IReadOnlyList<string> Tags,
    double? Match); // cosine similarity in [0,1] when the row came from a vector search

public sealed record RecipeDto(
    int Id,
    string Title,
    string Summary,
    string Cuisine,
    Difficulty Difficulty,
    int PrepMinutes,
    int CookMinutes,
    int Servings,
    IReadOnlyList<Ingredient> Ingredients,
    IReadOnlyList<string> Steps,
    IReadOnlyList<string> Tags,
    string? AuthorId,
    string? AuthorName,
    int ViewCount,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record RecipeStats(
    int RecipeCount,
    int CuisineCount,
    double AverageTotalMinutes,
    IReadOnlyList<TagCount> TopTags);

public sealed record TagCount(string Tag, int Count);

public sealed record RecipeQuery(string? Text = null, string? Tag = null, string? Cuisine = null, int Take = 24);

// ---- Write models ---------------------------------------------------------------------------
// One set of DataAnnotations drives validation in two places:
//   * Minimal APIs: .NET 10+ built-in validation (AddValidation) runs it before the handler and
//     returns a 400 ValidationProblem.
//   * Blazor: [ValidatableType] lets <DataAnnotationsValidator/> validate nested objects and
//     collections too (each ingredient row gets its own messages).

[ValidatableType]
public sealed class RecipeInput
{
    [Required, StringLength(120, MinimumLength = 3)]
    public string Title { get; set; } = "";

    [StringLength(500)]
    public string Summary { get; set; } = "";

    [Required, StringLength(40)]
    public string Cuisine { get; set; } = "";

    public Difficulty Difficulty { get; set; } = Difficulty.Easy;

    [Range(0, 600)]
    public int PrepMinutes { get; set; }

    [Range(0, 1440)]
    public int CookMinutes { get; set; }

    [Range(1, 100)]
    public int Servings { get; set; } = 4;

    [MinLength(1, ErrorMessage = "Add at least one ingredient.")]
    public List<IngredientInput> Ingredients { get; set; } = [];

    [MinLength(1, ErrorMessage = "Add at least one step.")]
    public List<string> Steps { get; set; } = [];

    [MaxLength(10, ErrorMessage = "Use at most 10 tags.")]
    public List<string> Tags { get; set; } = [];
}

public sealed class IngredientInput
{
    [Required(ErrorMessage = "Ingredient name is required."), StringLength(80)]
    public string Name { get; set; } = "";

    [Range(0, 10_000)]
    public decimal? Quantity { get; set; }

    [StringLength(20)]
    public string? Unit { get; set; }
}
