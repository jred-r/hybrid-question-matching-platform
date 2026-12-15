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

public interface IQuestionExtractor
{
    Task<IReadOnlyList<string>> ExtractAsync(Stream document, string fileName, CancellationToken cancellationToken);
}

public interface IBlobStorage
{
    Task<string> UploadAsync(Stream content, string blobPath, string contentType, CancellationToken cancellationToken);
    Task<Stream?> DownloadAsync(string blobPath, CancellationToken cancellationToken);
}

public interface IProcessingQueue
{
    Task PublishAsync(Guid jobId, string blobPath, string correlationId, CancellationToken cancellationToken);
}

public interface IPineconeRetriever
{
    Task<IReadOnlyList<Question>> RetrieveAsync(string text, int topK, CancellationToken cancellationToken);
}

public interface IJudgeProvider
{
    Task<string> JudgeAsync(string question, string candidate, CancellationToken cancellationToken);
}

public interface IPlatformRepository
{
    Task EnsureSchemaAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<Question>> GetQuestionsAsync(int page, int pageSize, CancellationToken cancellationToken);
    Task<int> CountQuestionsAsync(CancellationToken cancellationToken);
    Task<Question?> GetQuestionAsync(Guid id, CancellationToken cancellationToken);
    Task<Question> CreateQuestionAsync(Question question, CancellationToken cancellationToken);
    Task<IReadOnlyList<Question>> GetCandidateQuestionsAsync(string normalizedText, CancellationToken cancellationToken);
    Task<MatchingJob> CreateJobAsync(MatchingJob job, CancellationToken cancellationToken);
    Task<MatchingJob?> GetJobAsync(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<MatchingJob>> GetJobsAsync(CancellationToken cancellationToken);
    Task UpdateJobAsync(MatchingJob job, CancellationToken cancellationToken);
    Task<MatchResult> CreateMatchResultAsync(MatchResult result, CancellationToken cancellationToken);
    Task<IReadOnlyList<MatchResult>> GetMatchResultsAsync(Guid jobId, CancellationToken cancellationToken);
    Task<IReadOnlyList<MatchResult>> GetAllMatchResultsAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<ReviewItem>> GetPendingReviewsAsync(CancellationToken cancellationToken);
    Task<ReviewItem> CreateReviewAsync(ReviewItem item, CancellationToken cancellationToken);
    Task<ReviewItem?> GetReviewAsync(Guid id, CancellationToken cancellationToken);
    Task UpdateReviewAsync(ReviewItem item, CancellationToken cancellationToken);
    Task<IReadOnlyList<EvaluationRun>> GetEvaluationsAsync(CancellationToken cancellationToken);
    Task<EvaluationRun> CreateEvaluationAsync(EvaluationRun run, CancellationToken cancellationToken);
    Task<IReadOnlyList<Experiment>> GetExperimentsAsync(CancellationToken cancellationToken);
    Task<Experiment> CreateExperimentAsync(Experiment experiment, CancellationToken cancellationToken);
    Task<Experiment?> GetExperimentAsync(Guid id, CancellationToken cancellationToken);
    Task UpdateExperimentAsync(Experiment experiment, CancellationToken cancellationToken);
    Task AddExperimentResultsAsync(IEnumerable<ExperimentResult> results, CancellationToken cancellationToken);
    Task<IReadOnlyList<AuditLog>> GetAuditAsync(int limit, CancellationToken cancellationToken);
    Task AddAuditAsync(AuditLog log, CancellationToken cancellationToken);
    Task<IReadOnlyList<PlatformSetting>> GetSettingsAsync(CancellationToken cancellationToken);
    Task<PlatformSetting?> GetSettingAsync(string key, CancellationToken cancellationToken);
    Task SaveSettingAsync(PlatformSetting setting, CancellationToken cancellationToken);
    Task<IReadOnlyList<DriftSnapshot>> GetDriftAsync(CancellationToken cancellationToken);
    Task<PlatformAnalytics> GetAnalyticsAsync(CancellationToken cancellationToken);
}

public sealed record PlatformAnalytics(int Jobs, int Matches, int PendingReviews, double AverageConfidence);

public interface IPlatformInitializer
{
    Task InitializeAsync(bool ensureSchema, bool seedDemoData, CancellationToken cancellationToken);
}
