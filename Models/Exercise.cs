namespace RiyaziyyatLab.Models;

public class Exercise
{
    public int Id { get; set; }
    public string LessonId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string? CorrectAnswer { get; set; }
    public string? Solution { get; set; }
    public int SortOrder { get; set; }

    // Fənnə bağlılıq
    public int? SubjectId { get; set; }
    public Subject? Subject { get; set; }
    //public string? LessonId { get; set; }
    public Lesson? Lesson { get; set; }
}