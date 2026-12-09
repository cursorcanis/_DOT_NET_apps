using System.Net;

namespace RecipeBox.Tests;

/// <summary>Server-rendered pages are plain HTTP responses, so they can be tested without a browser.</summary>
public class BlazorPageTests(RecipeBoxAppFactory app) : IClassFixture<RecipeBoxAppFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Home_page_renders_stats()
    {
        var html = await app.CreateClientAs(null).GetStringAsync("/", Ct);

        Assert.Contains("RecipeBox", html);
        Assert.Contains("Popular tags", html);
    }

    [Fact]
    public async Task Recipe_search_page_renders_vector_ranked_results()
    {
        var html = await app.CreateClientAs(null).GetStringAsync("/recipes?q=spicy+chickpea+curry", Ct);

        Assert.Contains("Chana Masala", html);
        Assert.Contains("VECTOR_DISTANCE", html);
    }

    [Fact]
    public async Task Recipe_details_page_renders_ingredients_and_similar_recipes()
    {
        var html = await app.CreateClientAs(null).GetStringAsync("/recipes/1", Ct);

        Assert.Contains("Classic Margherita Pizza", html);
        Assert.Contains("san marzano tomatoes", html);
        Assert.Contains("More like this", html);
    }

    [Fact]
    public async Task Missing_recipe_page_returns_a_real_404()
    {
        var response = await app.CreateClientAs(null).GetAsync("/recipes/999999", Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("Not Found", await response.Content.ReadAsStringAsync(Ct));
    }

    [Fact]
    public async Task Editor_requires_sign_in()
    {
        var response = await app.CreateClientAs(null).GetAsync("/recipes/new", Ct);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("Account/Login", response.Headers.Location?.ToString());
    }
}
