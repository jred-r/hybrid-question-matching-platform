using System.Globalization;
using System.Text;
using HQMP.Application;

namespace HQMP.Application;

public sealed class QuestionNormalizer : IQuestionNormalizer
{
    public string Normalize(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;
        var normalized = text.Normalize(NormalizationForm.FormKC).ToLowerInvariant();
        normalized = new string(normalized.Where(c => char.IsLetterOrDigit(c) || char.IsWhiteSpace(c)).ToArray());
        return string.Join(' ', normalized.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }
}
