using System.Text.Json;
using HQMP.Application;
using HQMP.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;

namespace HQMP.Api.Controllers;

[ApiController]
[Route("api/v1")]
public sealed class PlatformController(IPlatformRepository repository) : ControllerBase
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
    [Authorize(Policy = "Admin")]
    [RequestSizeLimit(MaximumPdfSize)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaximumPdfSize)]
    public async Task<ActionResult<object>> Upload(
        [FromForm] IFormFile? file,
        [FromServices] IBlobStorage blobStorage,
        [FromServices] IProcessingQueue processingQueue,
        CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0) return BadRequest("A PDF file is required.");
        if (file.Length > MaximumPdfSize) return BadRequest("The PDF exceeds the 20 MB upload limit.");
        var fileName = Path.GetFileName(file.FileName);
        if (fileName.Length > 255 || !fileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
            return BadRequest("A PDF file with a valid file name is required.");

        await using var document = new MemoryStream((int)file.Length);
        await file.CopyToAsync(document, cancellationToken);
        var signatureLength = (int)Math.Min(document.Length, 1024);
        if (document.GetBuffer().AsSpan(0, signatureLength).IndexOf("%PDF-"u8) < 0)
            return BadRequest("The uploaded file does not have a valid PDF signature.");

        var job = new MatchingJob
        {
            FileName = fileName,
            BlobPath = $"uploads/{Guid.NewGuid():N}.pdf",
            Status = "Queued"
        };
        await repository.CreateJobAsync(job, cancellationToken);
        document.Position = 0;
        try
        {
            await blobStorage.UploadAsync(document, job.BlobPath, "application/pdf", cancellationToken);
            await processingQueue.PublishAsync(job.Id, job.BlobPath, job.CorrelationId, cancellationToken);
        }
        catch
        {
            job.Status = "Failed";
            job.CompletedAt = DateTimeOffset.UtcNow;
            await repository.UpdateJobAsync(job, CancellationToken.None);
            throw;
        }

        var currentJob = await repository.GetJobAsync(job.Id, CancellationToken.None) ?? job;
        var results = await repository.GetMatchResultsAsync(job.Id, CancellationToken.None);
        return AcceptedAtAction(nameof(GetJob), new { id = job.Id }, new
        {
            currentJob.Id,
            currentJob.Status,
            currentJob.CorrelationId,
            ExtractedQuestionCount = results.Count
        });
    }

    [HttpGet("jobs/{id:guid}")]
    [Authorize(Policy = "Admin")]
    public async Task<ActionResult<object>> GetJob(Guid id, CancellationToken cancellationToken)
    {
        var job = await repository.GetJobAsync(id, cancellationToken);
        if (job is null) return NotFound();
        var results = await repository.GetMatchResultsAsync(id, cancellationToken);
        return Ok(new { job, results });
    }

    [HttpGet("jobs")]
    [Authorize(Policy = "Admin")]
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
        if (request.Status is not ("Approved" or "Rejected" or "Overridden"))
            return BadRequest("Status must be Approved, Rejected, or Overridden.");
        item.Status = request.Status;
        var reviewerId = CurrentActor;
        item.ReviewerId = reviewerId;
        item.Notes = request.Notes;
        await repository.UpdateReviewAsync(item, cancellationToken);
        await repository.AddAuditAsync(new AuditLog
        {
            Actor = reviewerId,
            Action = "Review",
            ResourceType = "ReviewItem",
            ResourceId = item.Id.ToString(),
            DetailsJson = JsonSerializer.Serialize(new { item.Status, item.Notes })
        }, cancellationToken);
        return Ok(item);
    }

    [Authorize(Policy = "Admin")]
    [HttpGet("evaluation")]
    public async Task<IReadOnlyList<EvaluationRun>> GetEvaluations(CancellationToken cancellationToken) =>
        await repository.GetEvaluationsAsync(cancellationToken);

    [Authorize(Policy = "Admin")]
    [HttpPost("evaluation")]
    public ActionResult<EvaluationRun> CreateEvaluation() =>
        Problem(
            title: "Evaluation is not available",
            detail: "A labeled benchmark dataset is required before evaluation metrics can be calculated.",
            statusCode: StatusCodes.Status501NotImplemented);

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
        await repository.AddAuditAsync(new AuditLog { Actor = CurrentActor, Action = "Create", ResourceType = "Experiment", ResourceId = experiment.Id.ToString(), DetailsJson = request.WeightConfigurationJson }, cancellationToken);
        return Created($"/api/v1/experiments/{experiment.Id}", experiment);
    }

    [Authorize(Policy = "Admin")]
    [HttpPost("experiments/{id:guid}/run")]
    public async Task<ActionResult<Experiment>> RunExperiment(Guid id, CancellationToken cancellationToken)
    {
        var experiment = await repository.GetExperimentAsync(id, cancellationToken);
        if (experiment is null) return NotFound();
        return Problem(
            title: "Experiment execution is not available",
            detail: "Experiments require a labeled benchmark dataset and configurable matching weights.",
            statusCode: StatusCodes.Status501NotImplemented);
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
            setting = new PlatformSetting { Key = key, Value = request.Value, ChangedBy = CurrentActor };
        }
        else
        {
            setting.Value = request.Value;
            setting.Version++;
            setting.ChangedAt = DateTimeOffset.UtcNow;
            setting.ChangedBy = CurrentActor;
        }
        await repository.SaveSettingAsync(setting, cancellationToken);
        await repository.AddAuditAsync(new AuditLog { Actor = CurrentActor, Action = "Update", ResourceType = "Setting", ResourceId = key, DetailsJson = JsonSerializer.Serialize(new { request.Value }) }, cancellationToken);
        return Ok(setting);
    }

    [Authorize(Policy = "Admin")]
    [HttpGet("drift")]
    public async Task<IReadOnlyList<DriftSnapshot>> GetDrift(CancellationToken cancellationToken) =>
        await repository.GetDriftAsync(cancellationToken);

    public sealed record CreateQuestionRequest(string Text, string? Category);
    public sealed record ReviewDecisionRequest(string Status, string? Notes);
    public sealed record CreateExperimentRequest(string Name, string WeightConfigurationJson);
    public sealed record UpdateSettingRequest(string Value);
    public sealed record ActionSnapshot(IReadOnlyList<Question> Items, int Total, int Page, int PageSize);

    private string CurrentActor =>
        User.FindFirst("oid")?.Value
        ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
        ?? User.Identity?.Name
        ?? "authenticated-user";

    private const int MaximumPdfSize = 20 * 1024 * 1024;
}
