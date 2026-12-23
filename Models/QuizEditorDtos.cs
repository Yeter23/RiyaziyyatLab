namespace RiyaziyyatLab.Models;

public class QuizInput
{
    public string? Id { get; set; }
    public string Prompt { get; set; } = "";
    public List<string> Options { get; set; } = new() { "", "" };
    public int Correct { get; set; }
}

public class QuizDeckRequest
{
    public List<QuizInput> Quizzes { get; set; } = new();
}

public class QuizDeckData : QuizDeckRequest
{
    public string LessonId { get; set; } = "";
    public string LessonTitle { get; set; } = "";
    public int SubjectId { get; set; }
}