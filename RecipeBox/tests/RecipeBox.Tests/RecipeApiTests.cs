using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using RecipeBox.Web.Recipes;

namespace RecipeBox.Tests;

public class RecipeApiTests(RecipeBoxAppFactory app) : IClassFixture<RecipeBoxAppFactory>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static RecipeInput ValidInput(string title) => new()
    {
        Title = title,
        Summary = "A test recipe.",
        Cuisine = "Test",
        PrepMinutes = 5,
        CookMinutes = 10,
        Ingredients = [new() { Name = "water", Quantity = 1, Unit = "cup" }],
        Steps = ["Boil the water."],
        Tags = ["Test", "quick"],
    };

    [Fact]
    public async Task Lists_seeded_recipes()
    {
        var recipes = await app.CreateClientAs(null).GetFromJsonAsync<List<RecipeSummaryDto>>("/api/recipes", Json, Ct);

        Assert.NotNull(recipes);
        Assert.True(recipes.Count >= 12);
    }

    [Fact]
    public async Task Semantic_search_ranks_the_best_match_first_using_sql_server_vectors()
    {
        var hits = await app.CreateClientAs(null).GetFromJsonAsync<List<RecipeSummaryDto>>("/api/recipes?q=tomato%20soup", Json, Ct);

        Assert.NotNull(hits);
        Assert.Equal("Creamy Tomato Basil Soup", hits[0].Title);
        Assert.All(hits, h => Assert.NotNull(h.Match));
        Assert.Equal(hits.OrderByDescending(h => h.Match).Select(h => h.Id), hits.Select(h => h.Id));
    }

    [Fact]
    public async Task Tag_filter_queries_inside_the_json_column()
    {
        var hits = await app.CreateClientAs(null).GetFromJsonAsync<List<RecipeSummaryDto>>("/api/recipes?tag=vegan", Json, Ct);

        Assert.NotNull(hits);
        Assert.NotEmpty(hits);
        Assert.All(hits, h => Assert.Contains("vegan", h.Tags));
    }

    [Fact]
    public async Task Similar_recipes_exclude_the_source_and_are_ordered_by_similarity()
    {
        var hits = await app.CreateClientAs(null).GetFromJsonAsync<List<RecipeSummaryDto>>("/api/recipes/5/similar", Json, Ct);

        Assert.NotNull(hits);
        Assert.Equal(4, hits.Count);
        Assert.DoesNotContain(hits, h => h.Id == 5);
        Assert.Equal(hits.OrderByDescending(h => h.Match).Select(h => h.Id), hits.Select(h => h.Id));
    }

    [Fact]
    public async Task Stats_count_tags_from_the_json_column()
    {
        var stats = await app.CreateClientAs(null).GetFromJsonAsync<RecipeStats>("/api/stats", Json, Ct);

        Assert.NotNull(stats);
        Assert.True(stats.RecipeCount >= 12);
        Assert.Contains(stats.TopTags, t => t.Tag == "vegetarian" && t.Count >= 5);
    }

    [Fact]
    public async Task Unknown_recipe_returns_404()
    {
        var response = await app.CreateClientAs(null).GetAsync("/api/recipes/999999", Ct);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Writes_require_authentication()
    {
        var response = await app.CreateClientAs(null).PostAsJsonAsync("/api/recipes", ValidInput("Anonymous attempt"), Json, Ct);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Invalid_input_is_rejected_by_builtin_validation_with_a_problem_response()
    {
        var bad = ValidInput("x");          // too short
        bad.Ingredients = [];               // MinLength(1)
        bad.Servings = 0;                   // Range(1, 100)

        var response = await app.CreateClientAs("user-validation").PostAsJsonAsync("/api/recipes", bad, Json, Ct);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Ct));
        var errors = problem.RootElement.GetProperty("errors");
        var keys = errors.EnumerateObject().Select(p => p.Name).ToList();
        Assert.Contains(keys, k => k.Equals("Title", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(keys, k => k.Equals("Ingredients", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(keys, k => k.Equals("Servings", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Create_then_duplicate_title_conflicts()
    {
        var client = app.CreateClientAs("user-create");
        var title = $"Test Soup {Guid.NewGuid():N}"[..30];

        var created = await client.PostAsJsonAsync("/api/recipes", ValidInput(title), Json, Ct);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var dto = await created.Content.ReadFromJsonAsync<RecipeDto>(Json, Ct);
        Assert.NotNull(dto);
        Assert.Equal(title, dto.Title);
        Assert.Equal(["test", "quick"], dto.Tags);   // normalized to lower case
        Assert.Equal($"/api/recipes/{dto.Id}", created.Headers.Location?.OriginalString);

        var duplicate = await client.PostAsJsonAsync("/api/recipes", ValidInput("  " + title + "  "), Json, Ct);
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
    }

    [Fact]
    public async Task Only_the_author_can_update_a_recipe()
    {
        var stranger = await app.CreateClientAs("someone-else").PutAsJsonAsync("/api/recipes/1", ValidInput("Hijacked pizza"), Json, Ct);
        Assert.Equal(HttpStatusCode.Forbidden, stranger.StatusCode);
    }

    [Fact]
    public async Task Soft_delete_hides_the_recipe_and_restore_brings_it_back()
    {
        var client = app.CreateClientAs("user-delete");
        var created = await client.PostAsJsonAsync("/api/recipes", ValidInput($"Disposable {Guid.NewGuid():N}"[..28]), Json, Ct);
        var id = (await created.Content.ReadFromJsonAsync<RecipeDto>(Json, Ct))!.Id;

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/recipes/{id}", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/recipes/{id}", Ct)).StatusCode);

        var trash = await client.GetFromJsonAsync<List<RecipeSummaryDto>>("/api/recipes/trash", Json, Ct);
        Assert.Contains(trash!, r => r.Id == id);

        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/recipes/{id}/restore", null, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/recipes/{id}", Ct)).StatusCode);
    }

    [Fact]
    public async Task Activity_stream_pushes_server_sent_events()
    {
        var client = app.CreateClientAs(null);
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        cts.CancelAfter(TimeSpan.FromSeconds(15));

        // Viewing a recipe page publishes a "Viewed" activity. Start generating views *before*
        // connecting: the in-memory TestServer only returns response headers once the first event
        // is written, and the subscription starts at an unknown moment, so one view could be missed.
        var viewer = Task.Run(async () =>
        {
            var browser = app.CreateClientAs(null);
            while (!cts.IsCancellationRequested)
            {
                await browser.GetAsync("/recipes/2", cts.Token);
                await Task.Delay(250, cts.Token);
            }
        }, cts.Token);

        using var response = await client.GetAsync("/api/activity", HttpCompletionOption.ResponseHeadersRead, cts.Token);
        Assert.Equal("text/event-stream", response.Content.Headers.ContentType?.MediaType);
        using var reader = new StreamReader(await response.Content.ReadAsStreamAsync(cts.Token));

        string? line;
        var sawEvent = false;
        while ((line = await reader.ReadLineAsync(cts.Token)) is not null)
        {
            if (line == "event: recipe") sawEvent = true;
            if (sawEvent && line.StartsWith("data:") && line.Contains("Viewed"))
            {
                await cts.CancelAsync();
                await Assert.ThrowsAnyAsync<OperationCanceledException>(() => viewer);
                return;
            }
        }
        Assert.Fail("No activity event received.");
    }

    [Fact]
    public async Task OpenApi_document_is_served()
    {
        using var doc = JsonDocument.Parse(await app.CreateClientAs(null).GetStringAsync("/openapi/v1.json", Ct));

        Assert.StartsWith("3.", doc.RootElement.GetProperty("openapi").GetString());
        Assert.True(doc.RootElement.GetProperty("paths").TryGetProperty("/api/recipes", out _));
    }
}
