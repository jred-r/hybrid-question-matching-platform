using HQMP.Application;
using HQMP.Domain;

namespace HQMP.Infrastructure;

public sealed class PlatformInitializer(
    IPlatformRepository repository,
    IQuestionNormalizer normalizer) : IPlatformInitializer
{
    private static readonly (string Text, string Category)[] DemoQuestions =
    [
        ("What is the primary purpose of encryption?", "Security"),
        ("How do you identify a phishing email?", "Security Awareness"),
        ("Which Azure service provides managed relational database hosting?", "Cloud"),
        ("What is the difference between authentication and authorization?", "Identity"),
        ("What should employees do before installing software?", "Compliance")
    ];

    public async Task InitializeAsync(bool ensureSchema, bool seedDemoData, CancellationToken cancellationToken)
    {
        if (ensureSchema)
            await repository.EnsureSchemaAsync(cancellationToken);
        if (!seedDemoData || await repository.CountQuestionsAsync(cancellationToken) > 0)
            return;

        foreach (var (text, category) in DemoQuestions)
        {
            await repository.CreateQuestionAsync(new Question
            {
                Text = text,
                NormalizedText = normalizer.Normalize(text),
                Category = category
            }, cancellationToken);
        }
    }
}
