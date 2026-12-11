using System.Text.RegularExpressions;
using RiyaziyyatLab.Models;

namespace RiyaziyyatLab.Services;

public class AnswerCheckService
{
    private static readonly Dictionary<char, char> Superscripts = new()
    {
        ['⁰'] = '0',
        ['¹'] = '1',
        ['²'] = '2',
        ['³'] = '3',
        ['⁴'] = '4',
        ['⁵'] = '5',
        ['⁶'] = '6',
        ['⁷'] = '7',
        ['⁸'] = '8',
        ['⁹'] = '9'
    };

    // Test sualı: istifadəçi variantın indeksini seçir
    public AnswerResult CheckQuiz(QuizQuestion question, int selectedIndex)
    {
        bool isCorrect = selectedIndex == question.Correct;

        return new AnswerResult(
            isCorrect,
            question.Options[question.Correct],
            Array.Empty<string>(),
            question.Explanation);
    }

    // Açıq cavablı məşq: istifadəçi cavabı mətn kimi yazır
    public AnswerResult CheckOpen(Question question, string? userInput)
    {
        bool isCorrect = Normalize(userInput) == Normalize(question.Answer);

        return new AnswerResult(isCorrect, question.Answer, question.Steps);
    }

    // Hər iki mətni müqayisə üçün eyni formaya salır
    public static string Normalize(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return "";

        var s = text.Trim().ToLowerInvariant();

        // x² → x^2, x¹⁰ → x^10
        s = Regex.Replace(s, "[⁰¹²³⁴⁵⁶⁷⁸⁹]+",
            m => "^" + new string(m.Value.Select(c => Superscripts[c]).ToArray()));

        s = s.Replace('−', '-')
             .Replace('–', '-')
             .Replace('×', '*')
             .Replace('·', '*')
             .Replace('÷', '/')
             .Replace('′', '\'')
             .Replace(',', '.');

        // bütün boşluqları sil
        s = Regex.Replace(s, @"\s+", "");

        return s;
    }
}