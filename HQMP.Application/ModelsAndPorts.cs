using HQMP.Domain;

namespace HQMP.Application;

public sealed record StrategyScore(string Name, double Score, string Reason, long LatencyMs);
public sealed record MatchRequest(string ExtractedQuestion);
public sealed record MatchResponse(
    Guid? RepositoryQuestionId,
    string? RepositoryQuestion,
    double FinalScore,
    string Confidence,
    string Explanation,
    IReadOnlyList<StrategyScore> StrategyScores);

public interface IQuestionNormalizer
{
    string Normalize(string text);
}

public interface ICandidateRetriever
{
    Task<IReadOnlyList<Question>> RetrieveAsync(string normalizedText, CancellationToken cancellationToken);
}

public interface ISemanticScoringProvider
{
    Task<double> ScoreAsync(string left, string right, CancellationToken cancellationToken);
}

public interface IMatchingEngine
{
    Task<MatchResponse> MatchAsync(MatchRequest request, CancellationToken cancellationToken);
}
