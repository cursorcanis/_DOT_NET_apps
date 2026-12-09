using System.Globalization;

namespace RecipeBox.Web.Domain;

/// <summary>
/// C# 14 extension members: extension <em>properties</em> (not just methods) grouped in an
/// <c>extension(...)</c> block. These are in-memory helpers; EF never sees them.
/// </summary>
public static class RecipeExtensions
{
    extension(Recipe recipe)
    {
        public int TotalMinutes => recipe.PrepMinutes + recipe.CookMinutes;

        /// <summary>The text that represents a recipe for semantic search.</summary>
        public string EmbeddingText =>
            string.Join('\n',
                recipe.Title, recipe.Title,            // title counts double
                recipe.Summary,
                recipe.Cuisine,
                string.Join(' ', recipe.Tags),
                string.Join(' ', recipe.Ingredients.Select(i => i.Name)));
    }

    extension(Ingredient ingredient)
    {
        public string Display
        {
            get
            {
                var qty = ingredient.Quantity is { } q ? q.ToString("0.##", CultureInfo.InvariantCulture) + " " : "";
                var unit = string.IsNullOrWhiteSpace(ingredient.Unit) ? "" : ingredient.Unit + " ";
                return $"{qty}{unit}{ingredient.Name}";
            }
        }
    }

    extension(int minutes)
    {
        /// <summary>"1 h 15 min" style formatting.</summary>
        public string AsDuration => minutes switch
        {
            <= 0 => "—",
            < 60 => $"{minutes} min",
            _ when minutes % 60 == 0 => $"{minutes / 60} h",
            _ => $"{minutes / 60} h {minutes % 60} min",
        };
    }
}
