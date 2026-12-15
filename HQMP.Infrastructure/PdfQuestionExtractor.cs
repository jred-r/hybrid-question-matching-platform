using System.Text.RegularExpressions;
using HQMP.Application;
using UglyToad.PdfPig;

namespace HQMP.Infrastructure;

public sealed class PdfQuestionExtractor : IQuestionExtractor
{
    public async Task<IReadOnlyList<string>> ExtractAsync(Stream document, string fileName, CancellationToken cancellationToken)
    {
        await Task.Yield();
        cancellationToken.ThrowIfCancellationRequested();

        using var pdf = PdfDocument.Open(document);
        var lines = pdf.GetPages()
            .SelectMany(page => page.Text.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            .Select(line => line.Trim())
            .ToList();

        var questions = lines
            .Select(line => Regex.Replace(line, @"^\s*(?:\d+[\.\)]|\([a-zA-Z0-9]+\))\s*", string.Empty).Trim())
            .Where(line => line.Length >= 8)
            .Select(line => line.EndsWith('?') ? line : line + "?")
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(500)
            .ToList();

        if (questions.Count > 0) return questions;

        var text = string.Join(" ", lines);
        return Regex.Matches(text, @"[^.!?]{8,}\?", RegexOptions.Multiline)
            .Select(match => match.Value.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(500)
            .ToList();
    }
}
