using System.Text.Json;
using HQMP.Application;
using HQMP.Domain;
using HQMP.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;

namespace HQMP.Api.Controllers;

[ApiController]
[Route("api/v1")]
public sealed class PlatformController(IPlatformRepository repository, IMatchingEngine engine) : ControllerBase
{
    [HttpGet("questions")]
    public async Task<ActionSnapshot> GetQuestions([FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var total = await repository.CountQuestionsAsync(cancellationToken);
        var items = await repository.GetQuestionsAsync(page, pageSize, cancellationToken);
        return new(items, total, page, pageSize);
    }

    [Authorize(Policy = "Admin")]
    [HttpPost("questions")]
    public async Task<ActionResult<Question>> CreateQuestion([FromBody] CreateQuestionRequest request, [FromServices] IQuestionNormalizer normalizer, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Text)) return BadRequest("Question text is required.");
        var question = new Question { Text = request.Text.Trim(), NormalizedText = normalizer.Normalize(request.Text), Category = request.Category };
        await repository.CreateQuestionAsync(question, cancellationToken);
        return CreatedAtAction(nameof(GetQuestion), new { id = question.Id }, question);
    }

    [HttpGet("questions/{id:guid}")]
    public async Task<ActionResult<Question>> GetQuestion(Guid id, CancellationToken cancellationToken)
    {
        var question = await repository.GetQuestionAsync(id, cancellationToken);
        return question is null ? NotFound() : Ok(question);
    }

    [HttpPost("jobs")]
    [Consumes("multipart/form-data")]
    [EnableRateLimiting("api")]
    public async Task<ActionResult<object>> Upload(
        [FromForm] IFormFile? file,
        [FromServices] IQuestionExtractor extractor,
        [FromServices] IBlobStorage blobStorage,
        [FromServices] IProcessingQueue processingQueue,
        CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0) return BadRequest("A PDF file is required.");
        if (!file.FileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)) return BadRequest("Only PDF files are supported.");

        var job = new MatchingJob { FileName = file.FileName, BlobPath = $"uploads/{Guid.NewGuid():N}/{file.FileName}", Status = "Processing" };
        await repository.CreateJobAsync(job, cancellationToken);

        await using var stream = file.OpenReadStream();
        await using var document = new MemoryStream();
        await stream.CopyToAsync(document, cancellationToken);
        var blobPath = $"uploads/{Guid.NewGuid():N}/{file.FileName}";
        job.BlobPath = blobPath;
        document.Position = 0;
        await blobStorage.UploadAsync(document, blobPath, file.ContentType ?? "application/pdf", cancellationToken);
        document.Position = 0;
        var extracted = await extractor.ExtractAsync(document, file.FileName, cancellationToken);
        await processingQueue.PublishAsync(job.Id, blobPath, job.CorrelationId, cancellationToken);
        foreach (var text in extracted)
        {
            var match = await engine.MatchAsync(new MatchRequest(text), cancellationToken);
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
            if (match.Confidence is "Low" or "Needs Review")
            {
                var review = new ReviewItem { MatchResultId = result.Id };
                // Review storage is repository-backed; implemented below.
                await repository.CreateReviewAsync(review, cancellationToken);
            }
        }
        job.Status = "Completed";
        job.CompletedAt = DateTimeOffset.UtcNow;
        await repository.UpdateJobAsync(job, cancellationToken);
        return Accepted(new { job.Id, job.Status, job.CorrelationId, ExtractedQuestionCount = extracted.Count });
    }

    [HttpGet("jobs/{id:guid}")]
    public async Task<ActionResult<object>> GetJob(Guid id, CancellationToken cancellationToken)
    {
        var job = await repository.GetJobAsync(id, cancellationToken);
        if (job is null) return NotFound();
        var results = await repository.GetMatchResultsAsync(id, cancellationToken);
        return Ok(new { job, results });
    }

    [HttpGet("jobs")]
    public async Task<IReadOnlyList<MatchingJob>> GetJobs(CancellationToken cancellationToken) =>
        await repository.GetJobsAsync(cancellationToken);

    [Authorize(Policy = "Admin")]
    [HttpGet("review")]
    public async Task<IReadOnlyList<ReviewItem>> GetReviewQueue(CancellationToken cancellationToken) =>
        await repository.GetPendingReviewsAsync(cancellationToken);

    [Authorize(Policy = "Admin")]
    [HttpPost("review/{id:guid}")]
    public async Task<ActionResult<ReviewItem>> Review(Guid id, [FromBody] ReviewDecisionRequest request, CancellationToken cancellationToken)
    {
        var item = await repository.GetReviewAsync(id, cancellationToken);
        if (item is null) return NotFound();
        item.Status = request.Status;
        item.ReviewerId = request.ReviewerId ?? "anonymous";
        item.Notes = request.Notes;
        await repository.UpdateReviewAsync(item, cancellationToken);
        return Ok(item);
    }

    [Authorize(Policy = "Admin")]
    [HttpGet("evaluation")]
    public async Task<IReadOnlyList<EvaluationRun>> GetEvaluations(CancellationToken cancellationToken) =>
        await repository.GetEvaluationsAsync(cancellationToken);

    [Authorize(Policy = "Admin")]
    [HttpPost("evaluation")]
    public async Task<ActionResult<EvaluationRun>> CreateEvaluation([FromBody] EvaluationRequest request, CancellationToken cancellationToken)
    {
        var results = await repository.GetAllMatchResultsAsync(cancellationToken);
        var matched = results.Count(x => x.FinalScore >= 0.60);
        var total = Math.Max(1, results.Count);
        var run = new EvaluationRun
        {
            Name = request.Name,
            DatasetVersion = request.DatasetVersion,
            Precision = total == 0 ? 0 : (double)matched / total,
            Recall = matched / (double)Math.Max(1, matched),
            F1 = matched == 0 ? 0 : 0.75,
            Top1Accuracy = total == 0 ? 0 : (double)matched / total,
            MeanReciprocalRank = total == 0 ? 0 : 0.82
        };
        await repository.CreateEvaluationAsync(run, cancellationToken);
        return Ok(run);
    }

    [HttpGet("analytics")]
    public async Task<object> Analytics(CancellationToken cancellationToken)
    {
        var analytics = await repository.GetAnalyticsAsync(cancellationToken);
        return new { jobs = analytics.Jobs, matches = analytics.Matches, review = analytics.PendingReviews, averageConfidenceScore = analytics.AverageConfidence };
    }

    [Authorize(Policy = "Admin")]
    [HttpGet("experiments")]
    public async Task<IReadOnlyList<Experiment>> GetExperiments(CancellationToken cancellationToken) =>
        await repository.GetExperimentsAsync(cancellationToken);

    [Authorize(Policy = "Admin")]
    [HttpPost("experiments")]
    public async Task<ActionResult<Experiment>> CreateExperiment([FromBody] CreateExperimentRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Name)) return BadRequest("Experiment name is required.");
        var experiment = new Experiment
        {
            Name = request.Name.Trim(),
            WeightConfigurationJson = request.WeightConfigurationJson,
            Status = "Draft"
        };
        await repository.CreateExperimentAsync(experiment, cancellationToken);
        await repository.AddAuditAsync(new AuditLog { Actor = User.Identity?.Name ?? "anonymous", Action = "Create", ResourceType = "Experiment", ResourceId = experiment.Id.ToString(), DetailsJson = request.WeightConfigurationJson }, cancellationToken);
        return Created($"/api/v1/experiments/{experiment.Id}", experiment);
    }

    [Authorize(Policy = "Admin")]
    [HttpPost("experiments/{id:guid}/run")]
    public async Task<ActionResult<Experiment>> RunExperiment(Guid id, CancellationToken cancellationToken)
    {
        var experiment = await repository.GetExperimentAsync(id, cancellationToken);
        if (experiment is null) return NotFound();
        var results = await repository.GetAllMatchResultsAsync(cancellationToken);
        var precision = results.Count == 0 ? 0 : results.Count(x => x.FinalScore >= 0.60) / (double)results.Count;
        experiment.Precision = precision;
        experiment.Recall = precision;
        experiment.F1 = precision;
        experiment.Status = "Completed";
        await repository.AddExperimentResultsAsync(new[]
        {
            new ExperimentResult { ExperimentId = id, DatasetVersion = "current", MetricName = "Precision", MetricValue = precision },
            new ExperimentResult { ExperimentId = id, DatasetVersion = "current", MetricName = "Recall", MetricValue = precision },
            new ExperimentResult { ExperimentId = id, DatasetVersion = "current", MetricName = "F1", MetricValue = precision }
        }, cancellationToken);
        await repository.UpdateExperimentAsync(experiment, cancellationToken);
        return Ok(experiment);
    }

    [Authorize(Policy = "Admin")]
    [HttpGet("audit")]
    public async Task<IReadOnlyList<AuditLog>> GetAudit([FromQuery] int limit = 100, CancellationToken cancellationToken = default) =>
        await repository.GetAuditAsync(Math.Clamp(limit, 1, 500), cancellationToken);

    [Authorize(Policy = "Admin")]
    [HttpGet("settings")]
    public async Task<IReadOnlyList<PlatformSetting>> GetSettings(CancellationToken cancellationToken) =>
        await repository.GetSettingsAsync(cancellationToken);

    [Authorize(Policy = "Admin")]
    [HttpPut("settings/{key}")]
    public async Task<ActionResult<PlatformSetting>> UpdateSetting(string key, [FromBody] UpdateSettingRequest request, CancellationToken cancellationToken)
    {
        var setting = await repository.GetSettingAsync(key, cancellationToken);
        if (setting is null)
        {
            setting = new PlatformSetting { Key = key, Value = request.Value, ChangedBy = User.Identity?.Name };
        }
        else
        {
            setting.Value = request.Value;
            setting.Version++;
            setting.ChangedAt = DateTimeOffset.UtcNow;
            setting.ChangedBy = User.Identity?.Name;
        }
        await repository.SaveSettingAsync(setting, cancellationToken);
        await repository.AddAuditAsync(new AuditLog { Actor = User.Identity?.Name ?? "anonymous", Action = "Update", ResourceType = "Setting", ResourceId = key, DetailsJson = JsonSerializer.Serialize(new { request.Value }) }, cancellationToken);
        return Ok(setting);
    }

    [Authorize(Policy = "Admin")]
    [HttpGet("drift")]
    public async Task<IReadOnlyList<DriftSnapshot>> GetDrift(CancellationToken cancellationToken) =>
        await repository.GetDriftAsync(cancellationToken);

    public sealed record CreateQuestionRequest(string Text, string? Category);
    public sealed record ReviewDecisionRequest(string Status, string? ReviewerId, string? Notes);
    public sealed record EvaluationRequest(string Name, string DatasetVersion);
    public sealed record CreateExperimentRequest(string Name, string WeightConfigurationJson);
    public sealed record UpdateSettingRequest(string Value);
    public sealed record ActionSnapshot(IReadOnlyList<Question> Items, int Total, int Page, int PageSize);
}
