namespace RiyaziyyatLab.Models;

public class MaterialListItem
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public string Type { get; set; } = "";
    public string Url { get; set; } = "";
    public string Description { get; set; } = "";
    public int? SubjectId { get; set; }
    public string? SubjectName { get; set; }
    public string? LessonId { get; set; }
    public string? LessonTitle { get; set; }
}