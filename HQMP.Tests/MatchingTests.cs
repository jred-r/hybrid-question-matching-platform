using HQMP.Application;
using HQMP.Domain;
using HQMP.Infrastructure;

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
        var engine = new EnsembleMatchingEngine(
            new QuestionNormalizer(),
            new StubRetriever([
                new Question { Text = "What is encryption?", NormalizedText = "what is encryption" }
            ]),
            new LocalSemanticScoringProvider());

        var result = await engine.MatchAsync(new MatchRequest("What is encryption?"), default);

        Assert.Equal("Very High", result.Confidence);
        Assert.Equal(1d, result.FinalScore);
        Assert.Equal(3, result.StrategyScores.Count);
    }

    [Fact]
    public async Task UnknownQuestion_ReturnsNeedsReview()
    {
        var engine = new EnsembleMatchingEngine(
            new QuestionNormalizer(),
            new StubRetriever([]),
            new LocalSemanticScoringProvider());

        var result = await engine.MatchAsync(new MatchRequest("No repository question"), default);

        Assert.Equal("Needs Review", result.Confidence);
        Assert.Null(result.RepositoryQuestionId);
    }

    private sealed class StubRetriever(IReadOnlyList<Question> questions) : ICandidateRetriever
    {
        public Task<IReadOnlyList<Question>> RetrieveAsync(string normalizedText, CancellationToken cancellationToken) =>
            Task.FromResult(questions);
    }
}
