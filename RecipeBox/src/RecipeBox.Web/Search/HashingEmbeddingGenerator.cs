using System.Text.RegularExpressions;
using Microsoft.Extensions.AI;
using RecipeBox.Web.Domain;

namespace RecipeBox.Web.Search;

/// <summary>
/// A local, deterministic, dependency-free <see cref="IEmbeddingGenerator{TInput,TEmbedding}"/>
/// that uses <em>feature hashing</em>: each word and each character trigram is hashed into one of
/// <see cref="Recipe.EmbeddingDimensions"/> buckets, and the vector is L2-normalised so cosine
/// distance works.
/// <para>
/// It captures shared vocabulary ("tomato" ~ "tomatoes"), not meaning ("pasta" !~ "noodles").
/// It exists so the SQL Server 2025 vector pipeline works fully offline. Because the app depends only
/// on the Microsoft.Extensions.AI abstraction, a real model (Ollama, Azure OpenAI, ...) can be
/// registered instead with no other code changes. If its dimension count differs, update
/// <see cref="Recipe.EmbeddingDimensions"/> and add a migration.
/// </para>
/// </summary>
public sealed partial class HashingEmbeddingGenerator : IEmbeddingGenerator<string, Embedding<float>>
{
    private const float WordWeight = 1.0f;
    private const float TrigramWeight = 0.35f;

    private static readonly HashSet<string> StopWords =
        ["a", "an", "and", "the", "of", "with", "in", "on", "for", "to", "or", "at", "by", "from", "into", "is", "it", "my", "your"];

    private readonly EmbeddingGeneratorMetadata _metadata =
        new("feature-hashing", defaultModelId: "fnv1a-trigram-v1", defaultModelDimensions: Recipe.EmbeddingDimensions);

    public int Dimensions => Recipe.EmbeddingDimensions;

    public Task<GeneratedEmbeddings<Embedding<float>>> GenerateAsync(
        IEnumerable<string> values,
        EmbeddingGenerationOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        var inputs = values as IReadOnlyCollection<string> ?? values.ToList();

        // C# 15 collection-expression arguments: `with(...)` passes constructor arguments
        // (here the capacity) while still using collection-expression syntax.
        List<Embedding<float>> embeddings = [with(capacity: inputs.Count)];
        foreach (var text in inputs)
        {
            cancellationToken.ThrowIfCancellationRequested();
            embeddings.Add(new Embedding<float>(Embed(text)) { ModelId = _metadata.DefaultModelId });
        }
        return Task.FromResult(new GeneratedEmbeddings<Embedding<float>>(embeddings));
    }

    /// <summary>Pure function at the heart of the generator; exposed for unit tests.</summary>
    internal static float[] Embed(string text)
    {
        var vector = new float[Recipe.EmbeddingDimensions];

        foreach (Match match in WordPattern().Matches(text.ToLowerInvariant()))
        {
            var word = Normalize(match.Value);
            if (word.Length < 2 || StopWords.Contains(word)) continue;

            Accumulate(vector, word, WordWeight);

            var padded = $"^{word}$";
            for (var i = 0; i + 3 <= padded.Length; i++)
            {
                Accumulate(vector, padded.AsSpan(i, 3), TrigramWeight);
            }
        }

        var norm = MathF.Sqrt(vector.Sum(v => v * v));
        if (norm > 0)
        {
            for (var i = 0; i < vector.Length; i++) vector[i] /= norm;
        }
        else
        {
            // SQL Server cosine distance is undefined for a zero vector; use a fixed unit vector.
            vector[0] = 1f;
        }
        return vector;
    }

    /// <summary>A very small stemmer: enough to fold common English plurals together.</summary>
    private static string Normalize(string word) => word switch
    {
        { Length: > 4 } when word.EndsWith("ies") => word[..^3] + "y",
        { Length: > 4 } when word.EndsWith("oes") => word[..^2],
        { Length: > 3 } when word.EndsWith('s') && !word.EndsWith("ss") => word[..^1],
        _ => word,
    };

    private static void Accumulate(float[] vector, ReadOnlySpan<char> feature, float weight)
    {
        var hash = Fnv1a(feature);
        var bucket = (int)(hash % (uint)vector.Length);
        // A second hash bit picks the sign, so collisions tend to cancel instead of pile up.
        var sign = (hash & 0x8000_0000) == 0 ? 1f : -1f;
        vector[bucket] += sign * weight;
    }

    /// <summary>FNV-1a: stable across processes (unlike string.GetHashCode).</summary>
    private static uint Fnv1a(ReadOnlySpan<char> s)
    {
        var hash = 2166136261u;
        foreach (var c in s)
        {
            hash ^= c;
            hash *= 16777619u;
        }
        return hash;
    }

    [GeneratedRegex(@"[\p{L}\p{N}]+")]
    private static partial Regex WordPattern();

    public object? GetService(Type serviceType, object? serviceKey = null) =>
        serviceKey is null && serviceType.IsInstanceOfType(this) ? this
        : serviceType == typeof(EmbeddingGeneratorMetadata) ? _metadata
        : null;

    public void Dispose() { }
}
