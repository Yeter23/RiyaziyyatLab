namespace RiyaziyyatLab.Models;

public record Attempt(string QuestionId, string LessonId, bool IsCorrect, DateTime At);