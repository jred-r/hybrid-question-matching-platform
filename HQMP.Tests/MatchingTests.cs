using HQMP.Application;
using HQMP.Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace HQMP.Tests;

public sealed class MatchingTests
{
    [Fact]
    public void Normalizer_ProducesStableText()
    {
        var normalizer = new QuestionNormalizer();
        Assert.Equal("what is encryption", normalizer.Normalize("  What --- IS   Encryption! "));
    }

    [Fact]
    public async Task ExactQuestion_ReturnsVeryHighConfidence()
    {
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;
        await using var db = new AppDbContext(options);
        await db.Database.EnsureCreatedAsync();
        db.Questions.Add(new HQMP.Domain.Question
        {
            Text = "What is encryption?",
            NormalizedText = "what is encryption"
        });
        await db.SaveChangesAsync();

        var engine = new EnsembleMatchingEngine(
            new QuestionNormalizer(),
            new SqliteCandidateRetriever(db),
            new LocalSemanticScoringProvider());
        var result = await engine.MatchAsync(new MatchRequest("What is encryption?"), default);

        Assert.Equal("Very High", result.Confidence);
        Assert.Equal(1d, result.FinalScore);
        Assert.Equal(3, result.StrategyScores.Count);
    }

    [Fact]
    public async Task UnknownQuestion_ReturnsNeedsReview()
    {
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;
        await using var db = new AppDbContext(options);
        await db.Database.EnsureCreatedAsync();

        var engine = new EnsembleMatchingEngine(new QuestionNormalizer(), new SqliteCandidateRetriever(db), new LocalSemanticScoringProvider());
        var result = await engine.MatchAsync(new MatchRequest("No repository question"), default);

        Assert.Equal("Needs Review", result.Confidence);
        Assert.Null(result.RepositoryQuestionId);
    }
}
