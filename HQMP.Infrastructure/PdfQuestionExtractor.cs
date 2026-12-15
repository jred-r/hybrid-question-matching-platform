using System.Text.RegularExpressions;
using HQMP.Application;
using UglyToad.PdfPig;

namespace HQMP.Infrastructure;

public sealed class PdfQuestionExtractor : IQuestionExtractor
{
    private static readonly Regex QuestionPrompt = new(
        @"^(?:who|what|when|where|why|which|how|is|are|can|could|does|do|did|will|would|should|has|have)\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public async Task<IReadOnlyList<string>> ExtractAsync(Stream document, CancellationToken cancellationToken)
    {
        await Task.Yield();
        cancellationToken.ThrowIfCancellationRequested();

        using var pdf = PdfDocument.Open(document);
        var lines = pdf.GetPages()
            .SelectMany(page => page.Text.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            .Select(line => line.Trim())
            .ToList();

        return lines
            .Select(line => Regex.Replace(line, @"^\s*(?:\d+[\.\)]|\([a-zA-Z0-9]+\))\s*", string.Empty).Trim())
            .Where(line => line.Length >= 8 && (line.EndsWith('?') || QuestionPrompt.IsMatch(line)))
            .Select(line => line.EndsWith('?') ? line : line.TrimEnd('.', '!', ' ') + "?")
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(500)
            .ToList();
    }
}
