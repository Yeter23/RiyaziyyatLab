namespace RiyaziyyatLab.Models
{
    public record AnswerResult
    (
        bool IsCorrect,
    string CorrectAnswer,
    IReadOnlyList<string> Steps,
    string Explanation = "");
    
}
