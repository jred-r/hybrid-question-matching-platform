using System.Diagnostics;
using System.Text.Json;
using HQMP.Application;
using HQMP.Domain;
using Microsoft.EntityFrameworkCore;

namespace HQMP.Infrastructure;

public sealed class LocalSemanticScoringProvider : ISemanticScoringProvider
{
    public Task<double> ScoreAsync(string left, string right, CancellationToken cancellationToken)
    {
        var a = left.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet();
        var b = right.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet();
        if (a.Count == 0 || b.Count == 0) return Task.FromResult(0d);
        var intersection = a.Intersect(b).Count();
        var score = (double)intersection / Math.Sqrt(a.Count * b.Count);
        return Task.FromResult(score);
    }
}

public sealed class SqliteCandidateRetriever(AppDbContext db) : ICandidateRetriever
{
    public async Task<IReadOnlyList<Question>> RetrieveAsync(string normalizedText, CancellationToken cancellationToken)
    {
        var exact = await db.Questions
            .Where(x => x.NormalizedText == normalizedText)
            .Take(5)
            .ToListAsync(cancellationToken);
        if (exact.Count > 0) return exact;

        var words = normalizedText.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(5).ToArray();
        var candidates = await db.Questions.AsNoTracking().Take(100).ToListAsync(cancellationToken);
        return candidates
            .Select(q => (Question: q, Score: words.Count(w => q.NormalizedText.Contains(w, StringComparison.Ordinal))))
            .OrderByDescending(x => x.Score)
            .Take(5)
            .Select(x => x.Question)
            .ToList();
    }
}

public sealed class EnsembleMatchingEngine(
    IQuestionNormalizer normalizer,
    ICandidateRetriever retriever,
    ISemanticScoringProvider semantic) : IMatchingEngine
{
    public async Task<MatchResponse> MatchAsync(MatchRequest request, CancellationToken cancellationToken)
    {
        var normalized = normalizer.Normalize(request.ExtractedQuestion);
        var candidates = await retriever.RetrieveAsync(normalized, cancellationToken);
        if (candidates.Count == 0)
        {
            return new MatchResponse(null, null, 0, "Needs Review", "No repository candidate found.", Array.Empty<StrategyScore>());
        }

        var ranked = new List<(Question Question, double Score, List<StrategyScore> Scores)>();
        foreach (var candidate in candidates)
        {
            var scores = new List<StrategyScore>();
            var exactStop = Stopwatch.StartNew();
            var exact = string.Equals(normalized, candidate.NormalizedText, StringComparison.Ordinal) ? 1d : 0d;
            scores.Add(new("Exact", exact, exact == 1 ? "Normalized text is identical." : "Normalized text differs.", exactStop.ElapsedMilliseconds));

            var fuzzyStop = Stopwatch.StartNew();
            var max = Math.Max(normalized.Length, candidate.NormalizedText.Length);
            var fuzzy = max == 0 ? 1d : 1d - (double)Levenshtein(normalized, candidate.NormalizedText) / max;
            scores.Add(new("Fuzzy", fuzzy, $"Levenshtein similarity: {fuzzy:P1}.", fuzzyStop.ElapsedMilliseconds));

            var semanticStop = Stopwatch.StartNew();
            var semanticScore = await semantic.ScoreAsync(normalized, candidate.NormalizedText, cancellationToken);
            scores.Add(new("Semantic", semanticScore, $"Local embedding-style token cosine: {semanticScore:P1}.", semanticStop.ElapsedMilliseconds));

            var final = exact * 0.45 + fuzzy * 0.35 + semanticScore * 0.20;
            ranked.Add((candidate, final, scores));
        }

        var best = ranked.OrderByDescending(x => x.Score).First();
        var confidence = best.Score switch
        {
            >= 0.95 => "Very High",
            >= 0.80 => "High",
            >= 0.60 => "Medium",
            >= 0.40 => "Low",
            _ => "Needs Review"
        };
        var explanation = $"{confidence} confidence. Exact={best.Scores[0].Score:P1}; fuzzy={best.Scores[1].Score:P1}; semantic={best.Scores[2].Score:P1}.";
        return new MatchResponse(best.Question.Id, best.Question.Text, best.Score, confidence, explanation, best.Scores);
    }

    private static int Levenshtein(string left, string right)
    {
        var previous = Enumerable.Range(0, right.Length + 1).ToArray();
        for (var i = 1; i <= left.Length; i++)
        {
            var current = new int[right.Length + 1];
            current[0] = i;
            for (var j = 1; j <= right.Length; j++)
            {
                var cost = left[i - 1] == right[j - 1] ? 0 : 1;
                current[j] = Math.Min(Math.Min(current[j - 1] + 1, previous[j] + 1), previous[j - 1] + cost);
            }
            previous = current;
        }
        return previous[right.Length];
    }
}
