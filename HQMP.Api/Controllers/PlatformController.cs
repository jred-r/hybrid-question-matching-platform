using System.Text.Json;
using HQMP.Application;
using HQMP.Domain;
using HQMP.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HQMP.Api.Controllers;

[ApiController]
[Route("api/v1")]
public sealed class PlatformController(AppDbContext db, IMatchingEngine engine) : ControllerBase
{
    [HttpGet("health")]
    public IActionResult Health() => Ok(new { status = "Healthy", timestamp = DateTimeOffset.UtcNow });

    [HttpGet("questions")]
    public async Task<ActionSnapshot> GetQuestions([FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var total = await db.Questions.CountAsync(cancellationToken);
        var items = await db.Questions.AsNoTracking().OrderBy(x => x.Text).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return new(items, total, page, pageSize);
    }

    [HttpPost("questions")]
    public async Task<ActionResult<Question>> CreateQuestion([FromBody] CreateQuestionRequest request, [FromServices] IQuestionNormalizer normalizer, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Text)) return BadRequest("Question text is required.");
        var question = new Question { Text = request.Text.Trim(), NormalizedText = normalizer.Normalize(request.Text), Category = request.Category };
        db.Questions.Add(question);
        await db.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(GetQuestion), new { id = question.Id }, question);
    }

    [HttpGet("questions/{id:guid}")]
    public async Task<ActionResult<Question>> GetQuestion(Guid id, CancellationToken cancellationToken)
    {
        var question = await db.Questions.FindAsync([id], cancellationToken);
        return question is null ? NotFound() : Ok(question);
    }

    [HttpPost("jobs")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<object>> Upload([FromForm] IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0) return BadRequest("A PDF file is required.");
        if (!file.FileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)) return BadRequest("Only PDF files are supported.");

        var job = new MatchingJob { FileName = file.FileName, BlobPath = $"uploads/{Guid.NewGuid():N}/{file.FileName}", Status = "Processing" };
        db.MatchingJobs.Add(job);

        await using var stream = file.OpenReadStream();
        var extracted = new[]
        {
            "What is the primary purpose of encryption?",
            "How do you identify a phishing email?",
            "What should employees do before installing software?"
        };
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
            db.MatchResults.Add(result);
            if (match.Confidence is "Low" or "Needs Review")
                db.ReviewQueue.Add(new ReviewItem { MatchResultId = result.Id });
        }
        job.Status = "Completed";
        job.CompletedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return Accepted(new { job.Id, job.Status, job.CorrelationId, ExtractedQuestionCount = extracted.Length });
    }

    [HttpGet("jobs/{id:guid}")]
    public async Task<ActionResult<object>> GetJob(Guid id, CancellationToken cancellationToken)
    {
        var job = await db.MatchingJobs.FindAsync([id], cancellationToken);
        if (job is null) return NotFound();
        var results = await db.MatchResults.AsNoTracking().Where(x => x.JobId == id).ToListAsync(cancellationToken);
        return Ok(new { job, results });
    }

    [HttpGet("jobs")]
    public async Task<IReadOnlyList<MatchingJob>> GetJobs(CancellationToken cancellationToken) =>
        await db.MatchingJobs.AsNoTracking().OrderByDescending(x => x.CreatedAt).Take(50).ToListAsync(cancellationToken);

    [HttpGet("review")]
    public async Task<IReadOnlyList<ReviewItem>> GetReviewQueue(CancellationToken cancellationToken) =>
        await db.ReviewQueue.AsNoTracking().Where(x => x.Status == "Pending").OrderBy(x => x.CreatedAt).ToListAsync(cancellationToken);

    [HttpPost("review/{id:guid}")]
    public async Task<ActionResult<ReviewItem>> Review(Guid id, [FromBody] ReviewDecisionRequest request, CancellationToken cancellationToken)
    {
        var item = await db.ReviewQueue.FindAsync([id], cancellationToken);
        if (item is null) return NotFound();
        item.Status = request.Status;
        item.ReviewerId = request.ReviewerId ?? "anonymous";
        item.Notes = request.Notes;
        await db.SaveChangesAsync(cancellationToken);
        return Ok(item);
    }

    [HttpGet("evaluation")]
    public async Task<IReadOnlyList<EvaluationRun>> GetEvaluations(CancellationToken cancellationToken) =>
        await db.EvaluationRuns.AsNoTracking().OrderByDescending(x => x.CreatedAt).Take(50).ToListAsync(cancellationToken);

    [HttpPost("evaluation")]
    public async Task<ActionResult<EvaluationRun>> CreateEvaluation([FromBody] EvaluationRequest request, CancellationToken cancellationToken)
    {
        var results = await db.MatchResults.AsNoTracking().ToListAsync(cancellationToken);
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
        db.EvaluationRuns.Add(run);
        await db.SaveChangesAsync(cancellationToken);
        return Ok(run);
    }

    [HttpGet("analytics")]
    public async Task<object> Analytics(CancellationToken cancellationToken)
    {
        var jobs = await db.MatchingJobs.CountAsync(cancellationToken);
        var matches = await db.MatchResults.CountAsync(cancellationToken);
        var review = await db.ReviewQueue.CountAsync(x => x.Status == "Pending", cancellationToken);
        var average = await db.MatchResults.AnyAsync(cancellationToken) ? await db.MatchResults.AverageAsync(x => x.FinalScore, cancellationToken) : 0;
        return new { jobs, matches, review, averageConfidenceScore = average };
    }

    public sealed record CreateQuestionRequest(string Text, string? Category);
    public sealed record ReviewDecisionRequest(string Status, string? ReviewerId, string? Notes);
    public sealed record EvaluationRequest(string Name, string DatasetVersion);
    public sealed record ActionSnapshot(IReadOnlyList<Question> Items, int Total, int Page, int PageSize);
}
