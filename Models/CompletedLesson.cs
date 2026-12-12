namespace RiyaziyyatLab.Models;

public class CompletedLesson
{
    public int Id { get; set; }
    public string LessonId { get; set; } = string.Empty;
    public DateTime CompletedAt { get; set; }
}