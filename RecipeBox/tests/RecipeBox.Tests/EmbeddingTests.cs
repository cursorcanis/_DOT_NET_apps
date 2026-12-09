using Microsoft.Extensions.AI;
using RecipeBox.Web.Domain;
using RecipeBox.Web.Search;

namespace RecipeBox.Tests;

public class EmbeddingTests
{
    private static float Cosine(float[] a, float[] b) => a.Zip(b).Sum(p => p.First * p.Second); // inputs are unit vectors

    [Fact]
    public void Embeddings_are_unit_length_with_the_configured_dimensions()
    {
        var v = HashingEmbeddingGenerator.Embed("Creamy tomato basil soup");

        Assert.Equal(Recipe.EmbeddingDimensions, v.Length);
        Assert.Equal(1f, MathF.Sqrt(v.Sum(x => x * x)), precision: 4);
    }

    [Fact]
    public void Embeddings_are_deterministic_across_calls()
    {
        Assert.Equal(HashingEmbeddingGenerator.Embed("garlic noodles"), HashingEmbeddingGenerator.Embed("garlic noodles"));
    }

    [Fact]
    public void Empty_text_still_produces_a_valid_unit_vector()
    {
        var v = HashingEmbeddingGenerator.Embed("  the and of ");
        Assert.Equal(1f, v.Sum(x => x * x), precision: 4);
    }

    [Fact]
    public void Plurals_and_shared_words_score_closer_than_unrelated_text()
    {
        var query = HashingEmbeddingGenerator.Embed("tomatoes");
        var related = HashingEmbeddingGenerator.Embed("roasted tomato soup");
        var unrelated = HashingEmbeddingGenerator.Embed("dark chocolate brownies");

        Assert.True(Cosine(query, related) > Cosine(query, unrelated) + 0.1f);
    }

    [Fact]
    public async Task Implements_the_MicrosoftExtensionsAI_abstraction()
    {
        using IEmbeddingGenerator<string, Embedding<float>> generator = new HashingEmbeddingGenerator();

        var result = await generator.GenerateAsync(["one", "two", "three"], cancellationToken: TestContext.Current.CancellationToken);
        var metadata = generator.GetService<EmbeddingGeneratorMetadata>();

        Assert.Equal(3, result.Count);
        Assert.All(result, e => Assert.Equal(Recipe.EmbeddingDimensions, e.Vector.Length));
        Assert.Equal(Recipe.EmbeddingDimensions, metadata?.DefaultModelDimensions);
    }

    [Theory]
    [InlineData(0, "—")]
    [InlineData(45, "45 min")]
    [InlineData(60, "1 h")]
    [InlineData(75, "1 h 15 min")]
    public void Duration_extension_property_formats_minutes(int minutes, string expected)
    {
        Assert.Equal(expected, minutes.AsDuration);
    }
}
