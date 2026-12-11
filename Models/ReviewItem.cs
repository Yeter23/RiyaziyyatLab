namespace RiyaziyyatLab.Models;

public record ReviewItem(
    string QuestionId,
    string LessonId,
    string LessonTitle,
    string Prompt,
    int WrongCount,
    DateTime LastAttemptAt);