namespace RiyaziyyatLab.Models;

public class Lesson
{
    public string Id { get; set; } = "";
    public int SortOrder { get; set; }
    public string Category { get; set; } = "";
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string Formula { get; set; } = "";
    public List<string> Steps { get; set; } = new();
    public List<string> Example { get; set; } = new();
    public string Source { get; set; } = "";
    public List<string> Refs { get; set; } = new();
    public string Topic { get; set; } = "";   // Mövzunun adı
    public int? SubjectId { get; set; }
    public Subject? Subject { get; set; }
}