namespace HQMP.Domain;

public sealed class Question
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Text { get; set; }
    public string NormalizedText { get; set; } = string.Empty;
    public string? Category { get; set; }
    public string Source { get; set; } = "Repository";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class MatchingJob
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string FileName { get; set; }
    public required string BlobPath { get; set; }
    public string Status { get; set; } = "Queued";
    public string CorrelationId { get; set; } = Guid.NewGuid().ToString("N");
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? CompletedAt { get; set; }
}

public sealed class MatchResult
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid JobId { get; set; }
    public required string ExtractedQuestion { get; set; }
    public Guid? RepositoryQuestionId { get; set; }
    public double FinalScore { get; set; }
    public string Confidence { get; set; } = "Needs Review";
    public required string Explanation { get; set; }
    public string StrategyScoresJson { get; set; } = "{}";
    public string DecisionRecordJson { get; set; } = "{}";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class ReviewItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid MatchResultId { get; set; }
    public string Status { get; set; } = "Pending";
    public string? ReviewerId { get; set; }
    public string? Notes { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class EvaluationRun
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Name { get; set; }
    public required string DatasetVersion { get; set; }
    public double Precision { get; set; }
    public double Recall { get; set; }
    public double F1 { get; set; }
    public double Top1Accuracy { get; set; }
    public double MeanReciprocalRank { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class GoldDataset
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Name { get; set; }
    public required string Version { get; set; }
    public string BlobPath { get; set; } = string.Empty;
    public int ItemCount { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class Experiment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Name { get; set; }
    public required string WeightConfigurationJson { get; set; }
    public string Status { get; set; } = "Draft";
    public double? F1 { get; set; }
    public double? Recall { get; set; }
    public double? Precision { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class ExperimentResult
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ExperimentId { get; set; }
    public required string DatasetVersion { get; set; }
    public double MetricValue { get; set; }
    public required string MetricName { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class PlatformSetting
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Key { get; set; }
    public required string Value { get; set; }
    public int Version { get; set; } = 1;
    public DateTimeOffset ChangedAt { get; set; } = DateTimeOffset.UtcNow;
    public string? ChangedBy { get; set; }
}

public sealed class AuditLog
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Actor { get; set; }
    public required string Action { get; set; }
    public required string ResourceType { get; set; }
    public string? ResourceId { get; set; }
    public string DetailsJson { get; set; } = "{}";
    public string CorrelationId { get; set; } = Guid.NewGuid().ToString("N");
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class DriftSnapshot
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public double AverageConfidence { get; set; }
    public double ReviewRate { get; set; }
    public double OverrideRate { get; set; }
    public double AverageLatencyMs { get; set; }
    public string Status { get; set; } = "Normal";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
