using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using HQMP.Application;
using HQMP.Domain;
using Microsoft.Extensions.Configuration;

namespace HQMP.Infrastructure;

public sealed class HttpPineconeRetriever(HttpClient httpClient, IConfiguration configuration) : IPineconeRetriever
{
    public async Task<IReadOnlyList<Question>> RetrieveAsync(string text, int topK, CancellationToken cancellationToken)
    {
        var endpoint = configuration["Pinecone:Endpoint"];
        var apiKey = configuration["Pinecone:ApiKey"];
        if (string.IsNullOrWhiteSpace(endpoint) || string.IsNullOrWhiteSpace(apiKey))
            return Array.Empty<Question>();

        httpClient.DefaultRequestHeaders.Remove("Api-Key");
        httpClient.DefaultRequestHeaders.TryAddWithoutValidation("Api-Key", apiKey);
        var request = new HttpRequestMessage(HttpMethod.Post, $"{endpoint.TrimEnd('/')}/query")
        {
            Content = new StringContent(JsonSerializer.Serialize(new { vector = Embedding(text), topK, includeMetadata = true }), Encoding.UTF8, "application/json")
        };
        using var response = await httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode) return Array.Empty<Question>();
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        var root = document.RootElement;
        if (!root.TryGetProperty("matches", out var matches)) return Array.Empty<Question>();

        return matches.EnumerateArray()
            .Select(match => match.TryGetProperty("metadata", out var metadata) && metadata.TryGetProperty("text", out var textProperty)
                ? new Question { Text = textProperty.GetString() ?? string.Empty, NormalizedText = textProperty.GetString() ?? string.Empty }
                : null)
            .Where(question => question is not null)
            .Cast<Question>()
            .Take(topK)
            .ToList();
    }

    private static float[] Embedding(string text)
    {
        var values = new float[32];
        for (var index = 0; index < text.Length; index++)
            values[index % values.Length] += char.ToLowerInvariant(text[index]);
        var norm = Math.Sqrt(values.Sum(value => value * value));
        return norm == 0 ? values : values.Select(value => (float)(value / norm)).ToArray();
    }
}

public sealed class MockJudgeProvider : IJudgeProvider
{
    public Task<string> JudgeAsync(string question, string candidate, CancellationToken cancellationToken)
    {
        var overlap = question.Split(' ').Intersect(candidate.Split(' '), StringComparer.OrdinalIgnoreCase).Count();
        return Task.FromResult(overlap >= 3
            ? "Candidate appears semantically related; requires human confirmation."
            : "Candidate appears weakly related; no automatic override.");
    }
}
