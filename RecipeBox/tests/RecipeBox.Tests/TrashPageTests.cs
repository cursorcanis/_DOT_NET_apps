using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using RecipeBox.Web.Recipes;

namespace RecipeBox.Tests;

/// <summary>
/// The trash page restores recipes with static-SSR form posts, so these tests drive it the way a
/// browser without JavaScript would: GET the page, read the form's hidden fields, POST them back.
/// </summary>
public partial class TrashPageTests(RecipeBoxAppFactory app) : IClassFixture<RecipeBoxAppFactory>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<RecipeDto> CreateAndDeleteAsync(HttpClient client, string title)
    {
        var input = new RecipeInput
        {
            Title = title, Cuisine = "Test",
            Ingredients = [new() { Name = "flour" }], Steps = ["Mix."],
        };
        var created = await (await client.PostAsJsonAsync("/api/recipes", input, Json, Ct)).Content.ReadFromJsonAsync<RecipeDto>(Json, Ct);
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/recipes/{created!.Id}", Ct)).StatusCode);
        return created;
    }

    [Fact]
    public async Task Trash_requires_sign_in()
    {
        var response = await app.CreateClientAs(null).GetAsync("/recipes/trash", Ct);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("Account/Login", response.Headers.Location?.ToString());
    }

    [Fact]
    public async Task Trash_lists_only_the_signed_in_users_deleted_recipes()
    {
        var mine = await CreateAndDeleteAsync(app.CreateClientAs("trash-owner"), $"Mine {Guid.NewGuid():N}"[..20]);
        var theirs = await CreateAndDeleteAsync(app.CreateClientAs("trash-other"), $"Theirs {Guid.NewGuid():N}"[..20]);

        var html = await app.CreateClientAs("trash-owner").GetStringAsync("/recipes/trash", Ct);

        Assert.Contains(mine.Title, html);
        Assert.DoesNotContain(theirs.Title, html);
    }

    [Fact]
    public async Task Restore_button_posts_a_form_that_brings_the_recipe_back()
    {
        var client = app.CreateClientAs("trash-restorer");
        var recipe = await CreateAndDeleteAsync(client, $"Restore me {Guid.NewGuid():N}"[..24]);

        // 1. GET the page and pull out this recipe's form fields (handler name + antiforgery token).
        var page = await client.GetStringAsync("/recipes/trash", Ct);
        var form = Regex.Match(page, $"""<form[^>]*>(?:(?!</form>).)*name="_handler" value="restore-{recipe.Id}"(?:(?!</form>).)*</form>""", RegexOptions.Singleline);
        Assert.True(form.Success, "Restore form not found in page.");
        var match = TokenPattern().Match(form.Value);
        var token = match.Groups[1].Success ? match.Groups[1].Value : match.Groups[2].Value;   // attribute order varies
        Assert.NotEmpty(token);

        // 2. POST it back exactly as a browser would (the antiforgery cookie rides along in the client).
        var response = await client.PostAsync("/recipes/trash", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["_handler"] = $"restore-{recipe.Id}",
            ["__RequestVerificationToken"] = token,
        }), Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("is back", await response.Content.ReadAsStringAsync(Ct));
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/recipes/{recipe.Id}", Ct)).StatusCode);
    }

    [GeneratedRegex("""name="__RequestVerificationToken"[^>]*value="([^"]+)"|value="([^"]+)"[^>]*name="__RequestVerificationToken""")]
    private static partial Regex TokenPattern();
}
