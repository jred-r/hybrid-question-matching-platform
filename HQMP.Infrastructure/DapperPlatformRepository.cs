using System.Data;
using Dapper;
using HQMP.Application;
using HQMP.Domain;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;

namespace HQMP.Infrastructure;

public sealed class GuidSqlTypeHandler : SqlMapper.TypeHandler<Guid>
{
    public override void SetValue(System.Data.IDbDataParameter parameter, Guid value) => parameter.Value = value.ToString();
    public override Guid Parse(object value) => Guid.Parse(value.ToString()!);
}

public sealed class NullableGuidSqlTypeHandler : SqlMapper.TypeHandler<Guid?>
{
    public override void SetValue(System.Data.IDbDataParameter parameter, Guid? value) => parameter.Value = value?.ToString();
    public override Guid? Parse(object value) => value is null or DBNull ? null : Guid.Parse(value.ToString()!);
}

public sealed class DateTimeOffsetSqlTypeHandler : SqlMapper.TypeHandler<DateTimeOffset>
{
    public override void SetValue(System.Data.IDbDataParameter parameter, DateTimeOffset value) => parameter.Value = value.ToString("O");
    public override DateTimeOffset Parse(object value) => DateTimeOffset.Parse(value.ToString()!);
}

public sealed class NullableDateTimeOffsetSqlTypeHandler : SqlMapper.TypeHandler<DateTimeOffset?>
{
    public override void SetValue(System.Data.IDbDataParameter parameter, DateTimeOffset? value) => parameter.Value = value?.ToString("O");
    public override DateTimeOffset? Parse(object value) => value is null or DBNull ? null : DateTimeOffset.Parse(value.ToString()!);
}

public sealed class DapperPlatformRepository(IConfiguration configuration) : IPlatformRepository
{
    static DapperPlatformRepository()
    {
        SqlMapper.AddTypeHandler(new GuidSqlTypeHandler());
        SqlMapper.AddTypeHandler(new NullableGuidSqlTypeHandler());
        SqlMapper.AddTypeHandler(new DateTimeOffsetSqlTypeHandler());
        SqlMapper.AddTypeHandler(new NullableDateTimeOffsetSqlTypeHandler());
    }
    private readonly string _connectionString =
        configuration["Database:AzureSqlConnection"] is { Length: > 0 } azure
            ? azure
            : configuration.GetConnectionString("Default") ?? "Data Source=hqmp.db";

    private IDbConnection OpenConnection()
    {
        if (_connectionString.StartsWith("Data Source=", StringComparison.OrdinalIgnoreCase))
            return new SqliteConnection(_connectionString);
        return new Microsoft.Data.SqlClient.SqlConnection(_connectionString);
    }

    public async Task EnsureSchemaAsync(CancellationToken cancellationToken)
    {
        using var connection = OpenConnection();
        connection.Open();
        if (connection is Microsoft.Data.SqlClient.SqlConnection)
        {
            const string azureSql = """
            IF OBJECT_ID(N'dbo.Questions', N'U') IS NULL CREATE TABLE dbo.Questions(Id nvarchar(36) PRIMARY KEY, Text nvarchar(4000) NOT NULL, NormalizedText nvarchar(4000) NOT NULL, Category nvarchar(500) NULL, Source nvarchar(100) NOT NULL, CreatedAt datetimeoffset NOT NULL);
            IF OBJECT_ID(N'dbo.MatchingJobs', N'U') IS NULL CREATE TABLE dbo.MatchingJobs(Id nvarchar(36) PRIMARY KEY, FileName nvarchar(500) NOT NULL, BlobPath nvarchar(1000) NOT NULL, Status nvarchar(100) NOT NULL, CorrelationId nvarchar(100) NOT NULL, CreatedAt datetimeoffset NOT NULL, CompletedAt datetimeoffset NULL);
            IF OBJECT_ID(N'dbo.MatchResults', N'U') IS NULL CREATE TABLE dbo.MatchResults(Id nvarchar(36) PRIMARY KEY, JobId nvarchar(36) NOT NULL, ExtractedQuestion nvarchar(4000) NOT NULL, RepositoryQuestionId nvarchar(36) NULL, FinalScore float NOT NULL, Confidence nvarchar(100) NOT NULL, Explanation nvarchar(4000) NOT NULL, StrategyScoresJson nvarchar(max) NOT NULL, DecisionRecordJson nvarchar(max) NOT NULL, CreatedAt datetimeoffset NOT NULL);
            IF OBJECT_ID(N'dbo.ReviewQueue', N'U') IS NULL CREATE TABLE dbo.ReviewQueue(Id nvarchar(36) PRIMARY KEY, MatchResultId nvarchar(36) NOT NULL, Status nvarchar(100) NOT NULL, ReviewerId nvarchar(500) NULL, Notes nvarchar(4000) NULL, CreatedAt datetimeoffset NOT NULL);
            IF OBJECT_ID(N'dbo.EvaluationRuns', N'U') IS NULL CREATE TABLE dbo.EvaluationRuns(Id nvarchar(36) PRIMARY KEY, Name nvarchar(500) NOT NULL, DatasetVersion nvarchar(100) NOT NULL, Precision float NOT NULL, Recall float NOT NULL, F1 float NOT NULL, Top1Accuracy float NOT NULL, MeanReciprocalRank float NOT NULL, CreatedAt datetimeoffset NOT NULL);
            IF OBJECT_ID(N'dbo.Experiments', N'U') IS NULL CREATE TABLE dbo.Experiments(Id nvarchar(36) PRIMARY KEY, Name nvarchar(500) NOT NULL, WeightConfigurationJson nvarchar(max) NOT NULL, Status nvarchar(100) NOT NULL, F1 float NULL, Recall float NULL, Precision float NULL, CreatedAt datetimeoffset NOT NULL);
            IF OBJECT_ID(N'dbo.ExperimentResults', N'U') IS NULL CREATE TABLE dbo.ExperimentResults(Id nvarchar(36) PRIMARY KEY, ExperimentId nvarchar(36) NOT NULL, DatasetVersion nvarchar(100) NOT NULL, MetricValue float NOT NULL, MetricName nvarchar(100) NOT NULL, CreatedAt datetimeoffset NOT NULL);
            IF OBJECT_ID(N'dbo.PlatformSettings', N'U') IS NULL CREATE TABLE dbo.PlatformSettings(Id nvarchar(36) PRIMARY KEY, Key nvarchar(500) NOT NULL UNIQUE, Value nvarchar(max) NOT NULL, Version int NOT NULL, ChangedAt datetimeoffset NOT NULL, ChangedBy nvarchar(500) NULL);
            IF OBJECT_ID(N'dbo.AuditLogs', N'U') IS NULL CREATE TABLE dbo.AuditLogs(Id nvarchar(36) PRIMARY KEY, Actor nvarchar(500) NOT NULL, Action nvarchar(500) NOT NULL, ResourceType nvarchar(500) NOT NULL, ResourceId nvarchar(500) NULL, DetailsJson nvarchar(max) NOT NULL, CorrelationId nvarchar(100) NOT NULL, CreatedAt datetimeoffset NOT NULL);
            IF OBJECT_ID(N'dbo.DriftSnapshots', N'U') IS NULL CREATE TABLE dbo.DriftSnapshots(Id nvarchar(36) PRIMARY KEY, AverageConfidence float NOT NULL, ReviewRate float NOT NULL, OverrideRate float NOT NULL, AverageLatencyMs float NOT NULL, Status nvarchar(100) NOT NULL, CreatedAt datetimeoffset NOT NULL);
            """;
            await connection.ExecuteAsync(azureSql);
            return;
        }
        const string sql = """
        CREATE TABLE IF NOT EXISTS Questions(Id TEXT PRIMARY KEY, Text TEXT NOT NULL, NormalizedText TEXT NOT NULL, Category TEXT NULL, Source TEXT NOT NULL, CreatedAt TEXT NOT NULL);
        CREATE TABLE IF NOT EXISTS MatchingJobs(Id TEXT PRIMARY KEY, FileName TEXT NOT NULL, BlobPath TEXT NOT NULL, Status TEXT NOT NULL, CorrelationId TEXT NOT NULL, CreatedAt TEXT NOT NULL, CompletedAt TEXT NULL);
        CREATE TABLE IF NOT EXISTS MatchResults(Id TEXT PRIMARY KEY, JobId TEXT NOT NULL, ExtractedQuestion TEXT NOT NULL, RepositoryQuestionId TEXT NULL, FinalScore REAL NOT NULL, Confidence TEXT NOT NULL, Explanation TEXT NOT NULL, StrategyScoresJson TEXT NOT NULL, DecisionRecordJson TEXT NOT NULL, CreatedAt TEXT NOT NULL);
        CREATE TABLE IF NOT EXISTS ReviewQueue(Id TEXT PRIMARY KEY, MatchResultId TEXT NOT NULL, Status TEXT NOT NULL, ReviewerId TEXT NULL, Notes TEXT NULL, CreatedAt TEXT NOT NULL);
        CREATE TABLE IF NOT EXISTS EvaluationRuns(Id TEXT PRIMARY KEY, Name TEXT NOT NULL, DatasetVersion TEXT NOT NULL, Precision REAL NOT NULL, Recall REAL NOT NULL, F1 REAL NOT NULL, Top1Accuracy REAL NOT NULL, MeanReciprocalRank REAL NOT NULL, CreatedAt TEXT NOT NULL);
        CREATE TABLE IF NOT EXISTS Experiments(Id TEXT PRIMARY KEY, Name TEXT NOT NULL, WeightConfigurationJson TEXT NOT NULL, Status TEXT NOT NULL, F1 REAL NULL, Recall REAL NULL, Precision REAL NULL, CreatedAt TEXT NOT NULL);
        CREATE TABLE IF NOT EXISTS ExperimentResults(Id TEXT PRIMARY KEY, ExperimentId TEXT NOT NULL, DatasetVersion TEXT NOT NULL, MetricValue REAL NOT NULL, MetricName TEXT NOT NULL, CreatedAt TEXT NOT NULL);
        CREATE TABLE IF NOT EXISTS PlatformSettings(Id TEXT PRIMARY KEY, Key TEXT NOT NULL UNIQUE, Value TEXT NOT NULL, Version INTEGER NOT NULL, ChangedAt TEXT NOT NULL, ChangedBy TEXT NULL);
        CREATE TABLE IF NOT EXISTS AuditLogs(Id TEXT PRIMARY KEY, Actor TEXT NOT NULL, Action TEXT NOT NULL, ResourceType TEXT NOT NULL, ResourceId TEXT NULL, DetailsJson TEXT NOT NULL, CorrelationId TEXT NOT NULL, CreatedAt TEXT NOT NULL);
        CREATE TABLE IF NOT EXISTS DriftSnapshots(Id TEXT PRIMARY KEY, AverageConfidence REAL NOT NULL, ReviewRate REAL NOT NULL, OverrideRate REAL NOT NULL, AverageLatencyMs REAL NOT NULL, Status TEXT NOT NULL, CreatedAt TEXT NOT NULL);
        CREATE INDEX IF NOT EXISTS IX_Questions_NormalizedText ON Questions(NormalizedText);
        """;
        await connection.ExecuteAsync(sql);
    }

    public async Task<IReadOnlyList<Question>> GetQuestionsAsync(int page, int pageSize, CancellationToken ct)
    {
        using var connection = OpenConnection(); connection.Open();
        var items = await connection.QueryAsync<Question>("SELECT * FROM Questions ORDER BY Text LIMIT @PageSize OFFSET @Offset", new { PageSize = pageSize, Offset = (page - 1) * pageSize });
        return items.ToList();
    }
    public async Task<int> CountQuestionsAsync(CancellationToken ct) { using var c = OpenConnection(); c.Open(); return await c.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Questions"); }
    public async Task<Question?> GetQuestionAsync(Guid id, CancellationToken ct) { using var c = OpenConnection(); c.Open(); return await c.QuerySingleOrDefaultAsync<Question>("SELECT * FROM Questions WHERE Id=@Id", new { Id = id.ToString() }); }
    public async Task<Question> CreateQuestionAsync(Question q, CancellationToken ct) { using var c = OpenConnection(); c.Open(); await c.ExecuteAsync("INSERT INTO Questions(Id,Text,NormalizedText,Category,Source,CreatedAt) VALUES(@Id,@Text,@NormalizedText,@Category,@Source,@CreatedAt)", q); return q; }
    public async Task<IReadOnlyList<Question>> GetCandidateQuestionsAsync(string normalizedText, CancellationToken ct)
    {
        using var c = OpenConnection(); c.Open();
        var exact = (await c.QueryAsync<Question>("SELECT * FROM Questions WHERE NormalizedText=@Text LIMIT 5", new { Text = normalizedText })).ToList();
        if (exact.Count > 0) return exact;
        var all = (await c.QueryAsync<Question>("SELECT * FROM Questions LIMIT 100")).ToList();
        var words = normalizedText.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(5).ToArray();
        return all.Select(q => (q, Score: words.Count(w => q.NormalizedText.Contains(w, StringComparison.Ordinal))))
            .OrderByDescending(x => x.Score).Take(5).Select(x => x.q).ToList();
    }
    public async Task<MatchingJob> CreateJobAsync(MatchingJob job, CancellationToken ct) { using var c = OpenConnection(); c.Open(); await c.ExecuteAsync("INSERT INTO MatchingJobs(Id,FileName,BlobPath,Status,CorrelationId,CreatedAt,CompletedAt) VALUES(@Id,@FileName,@BlobPath,@Status,@CorrelationId,@CreatedAt,@CompletedAt)", job); return job; }
    public async Task<MatchingJob?> GetJobAsync(Guid id, CancellationToken ct) { using var c = OpenConnection(); c.Open(); return await c.QuerySingleOrDefaultAsync<MatchingJob>("SELECT * FROM MatchingJobs WHERE Id=@Id", new { Id = id.ToString() }); }
    public async Task<IReadOnlyList<MatchingJob>> GetJobsAsync(CancellationToken ct) { using var c = OpenConnection(); c.Open(); return (await c.QueryAsync<MatchingJob>("SELECT * FROM MatchingJobs ORDER BY CreatedAt DESC LIMIT 50")).ToList(); }
    public async Task UpdateJobAsync(MatchingJob job, CancellationToken ct) { using var c = OpenConnection(); c.Open(); await c.ExecuteAsync("UPDATE MatchingJobs SET Status=@Status, CompletedAt=@CompletedAt, BlobPath=@BlobPath WHERE Id=@Id", job); }
    public async Task<MatchResult> CreateMatchResultAsync(MatchResult r, CancellationToken ct) { using var c = OpenConnection(); c.Open(); await c.ExecuteAsync("INSERT INTO MatchResults(Id,JobId,ExtractedQuestion,RepositoryQuestionId,FinalScore,Confidence,Explanation,StrategyScoresJson,DecisionRecordJson,CreatedAt) VALUES(@Id,@JobId,@ExtractedQuestion,@RepositoryQuestionId,@FinalScore,@Confidence,@Explanation,@StrategyScoresJson,@DecisionRecordJson,@CreatedAt)", r); return r; }
    public async Task<IReadOnlyList<MatchResult>> GetMatchResultsAsync(Guid jobId, CancellationToken ct) { using var c = OpenConnection(); c.Open(); return (await c.QueryAsync<MatchResult>("SELECT * FROM MatchResults WHERE JobId=@Id", new { Id = jobId.ToString() })).ToList(); }
    public async Task<IReadOnlyList<MatchResult>> GetAllMatchResultsAsync(CancellationToken ct) { using var c = OpenConnection(); c.Open(); return (await c.QueryAsync<MatchResult>("SELECT * FROM MatchResults")).ToList(); }
    public async Task<IReadOnlyList<ReviewItem>> GetPendingReviewsAsync(CancellationToken ct) { using var c = OpenConnection(); c.Open(); return (await c.QueryAsync<ReviewItem>("SELECT * FROM ReviewQueue WHERE Status='Pending' ORDER BY CreatedAt")).ToList(); }
    public async Task<ReviewItem> CreateReviewAsync(ReviewItem item, CancellationToken ct) { using var c = OpenConnection(); c.Open(); await c.ExecuteAsync("INSERT INTO ReviewQueue(Id,MatchResultId,Status,ReviewerId,Notes,CreatedAt) VALUES(@Id,@MatchResultId,@Status,@ReviewerId,@Notes,@CreatedAt)", item); return item; }
    public async Task<ReviewItem?> GetReviewAsync(Guid id, CancellationToken ct) { using var c = OpenConnection(); c.Open(); return await c.QuerySingleOrDefaultAsync<ReviewItem>("SELECT * FROM ReviewQueue WHERE Id=@Id", new { Id = id.ToString() }); }
    public async Task UpdateReviewAsync(ReviewItem item, CancellationToken ct) { using var c = OpenConnection(); c.Open(); await c.ExecuteAsync("UPDATE ReviewQueue SET Status=@Status, ReviewerId=@ReviewerId, Notes=@Notes WHERE Id=@Id", item); }
    public async Task<IReadOnlyList<EvaluationRun>> GetEvaluationsAsync(CancellationToken ct) { using var c = OpenConnection(); c.Open(); return (await c.QueryAsync<EvaluationRun>("SELECT * FROM EvaluationRuns ORDER BY CreatedAt DESC LIMIT 50")).ToList(); }
    public async Task<EvaluationRun> CreateEvaluationAsync(EvaluationRun run, CancellationToken ct) { using var c = OpenConnection(); c.Open(); await c.ExecuteAsync("INSERT INTO EvaluationRuns(Id,Name,DatasetVersion,Precision,Recall,F1,Top1Accuracy,MeanReciprocalRank,CreatedAt) VALUES(@Id,@Name,@DatasetVersion,@Precision,@Recall,@F1,@Top1Accuracy,@MeanReciprocalRank,@CreatedAt)", run); return run; }
    public async Task<IReadOnlyList<Experiment>> GetExperimentsAsync(CancellationToken ct) { using var c = OpenConnection(); c.Open(); return (await c.QueryAsync<Experiment>("SELECT * FROM Experiments ORDER BY CreatedAt DESC")).ToList(); }
    public async Task<Experiment> CreateExperimentAsync(Experiment experiment, CancellationToken ct) { using var c = OpenConnection(); c.Open(); await c.ExecuteAsync("INSERT INTO Experiments(Id,Name,WeightConfigurationJson,Status,F1,Recall,Precision,CreatedAt) VALUES(@Id,@Name,@WeightConfigurationJson,@Status,@F1,@Recall,@Precision,@CreatedAt)", experiment); return experiment; }
    public async Task<Experiment?> GetExperimentAsync(Guid id, CancellationToken ct) { using var c = OpenConnection(); c.Open(); return await c.QuerySingleOrDefaultAsync<Experiment>("SELECT * FROM Experiments WHERE Id=@Id", new { Id = id.ToString() }); }
    public async Task UpdateExperimentAsync(Experiment experiment, CancellationToken ct) { using var c = OpenConnection(); c.Open(); await c.ExecuteAsync("UPDATE Experiments SET Status=@Status,F1=@F1,Recall=@Recall,Precision=@Precision WHERE Id=@Id", experiment); }
    public async Task AddExperimentResultsAsync(IEnumerable<ExperimentResult> results, CancellationToken ct) { using var c = OpenConnection(); c.Open(); await c.ExecuteAsync("INSERT INTO ExperimentResults(Id,ExperimentId,DatasetVersion,MetricValue,MetricName,CreatedAt) VALUES(@Id,@ExperimentId,@DatasetVersion,@MetricValue,@MetricName,@CreatedAt)", results); }
    public async Task<IReadOnlyList<AuditLog>> GetAuditAsync(int limit, CancellationToken ct) { using var c = OpenConnection(); c.Open(); return (await c.QueryAsync<AuditLog>("SELECT * FROM AuditLogs ORDER BY CreatedAt DESC LIMIT @Limit", new { Limit = limit })).ToList(); }
    public async Task AddAuditAsync(AuditLog log, CancellationToken ct) { using var c = OpenConnection(); c.Open(); await c.ExecuteAsync("INSERT INTO AuditLogs(Id,Actor,Action,ResourceType,ResourceId,DetailsJson,CorrelationId,CreatedAt) VALUES(@Id,@Actor,@Action,@ResourceType,@ResourceId,@DetailsJson,@CorrelationId,@CreatedAt)", log); }
    public async Task<IReadOnlyList<PlatformSetting>> GetSettingsAsync(CancellationToken ct) { using var c = OpenConnection(); c.Open(); return (await c.QueryAsync<PlatformSetting>("SELECT * FROM PlatformSettings ORDER BY Key")).ToList(); }
    public async Task<PlatformSetting?> GetSettingAsync(string key, CancellationToken ct) { using var c = OpenConnection(); c.Open(); return await c.QuerySingleOrDefaultAsync<PlatformSetting>("SELECT * FROM PlatformSettings WHERE Key=@Key", new { Key = key }); }
    public async Task SaveSettingAsync(PlatformSetting setting, CancellationToken ct) { using var c = OpenConnection(); c.Open(); await c.ExecuteAsync("INSERT INTO PlatformSettings(Id,Key,Value,Version,ChangedAt,ChangedBy) VALUES(@Id,@Key,@Value,@Version,@ChangedAt,@ChangedBy) ON CONFLICT(Key) DO UPDATE SET Value=excluded.Value,Version=excluded.Version,ChangedAt=excluded.ChangedAt,ChangedBy=excluded.ChangedBy", setting); }
    public async Task<IReadOnlyList<DriftSnapshot>> GetDriftAsync(CancellationToken ct) { using var c = OpenConnection(); c.Open(); return (await c.QueryAsync<DriftSnapshot>("SELECT * FROM DriftSnapshots ORDER BY CreatedAt DESC LIMIT 100")).ToList(); }
    public async Task<PlatformAnalytics> GetAnalyticsAsync(CancellationToken ct)
    {
        using var c = OpenConnection(); c.Open();
        var jobs = await c.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM MatchingJobs");
        var matches = await c.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM MatchResults");
        var reviews = await c.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM ReviewQueue WHERE Status='Pending'");
        var average = matches == 0 ? 0 : await c.ExecuteScalarAsync<double>("SELECT AVG(FinalScore) FROM MatchResults");
        return new PlatformAnalytics(jobs, matches, reviews, average);
    }
}
