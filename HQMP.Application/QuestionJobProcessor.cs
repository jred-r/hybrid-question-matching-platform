using System.Text.Json;
using HQMP.Domain;

namespace HQMP.Application;

public sealed class QuestionJobProcessor(
    IPlatformRepository repository,
    IBlobStorage blobStorage,
    IQuestionExtractor extractor,
    IMatchingEngine matchingEngine) : IQuestionJobProcessor
{
    public async Task ProcessAsync(Guid jobId, CancellationToken cancellationToken)
    {
        var job = await repository.GetJobAsync(jobId, cancellationToken)
            ?? throw new KeyNotFoundException($"Matching job '{jobId}' was not found.");
        if (job.Status == "Completed")
            return;

        job.Status = "Processing";
        await repository.UpdateJobAsync(job, cancellationToken);

        try
        {
            await using var document = await blobStorage.DownloadAsync(job.BlobPath, cancellationToken)
                ?? throw new FileNotFoundException("The uploaded document could not be found.");
            var extractedQuestions = await extractor.ExtractAsync(document, cancellationToken);
            var existingResults = await repository.GetMatchResultsAsync(jobId, cancellationToken);
            var processedQuestions = existingResults
                .Select(result => result.ExtractedQuestion)
                .ToHashSet(StringComparer.Ordinal);

            foreach (var text in extractedQuestions.Where(text => !processedQuestions.Contains(text)))
            {
                var match = await matchingEngine.MatchAsync(new MatchRequest(text), cancellationToken);
                var result = new MatchResult
                {
                    JobId = job.Id,
                    ExtractedQuestion = text,
                    RepositoryQuestionId = match.RepositoryQuestionId,
                    FinalScore = match.FinalScore,
                    Confidence = match.Confidence,
                    Explanation = match.Explanation,
                    StrategyScoresJson = JsonSerializer.Serialize(match.StrategyScores),
                    DecisionRecordJson = JsonSerializer.Serialize(new
                    {
                        JobId = job.Id,
                        match.RepositoryQuestionId,
                        match.FinalScore,
                        match.Confidence,
                        match.Explanation,
                        match.StrategyScores,
                        DecisionVersion = "1.0",
                        Timestamp = DateTimeOffset.UtcNow
                    })
                };
                await repository.CreateMatchResultAsync(result, cancellationToken);
                processedQuestions.Add(text);

                if (match.Confidence is "Low" or "Needs Review")
                    await repository.CreateReviewAsync(new ReviewItem { MatchResultId = result.Id }, cancellationToken);
            }

            job.Status = "Completed";
            job.CompletedAt = DateTimeOffset.UtcNow;
            await repository.UpdateJobAsync(job, cancellationToken);
        }
        catch
        {
            job.Status = "Failed";
            job.CompletedAt = DateTimeOffset.UtcNow;
            await repository.UpdateJobAsync(job, CancellationToken.None);
            throw;
        }
    }
}
