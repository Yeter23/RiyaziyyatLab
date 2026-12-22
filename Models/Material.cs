namespace RiyaziyyatLab.Models;

public class Material
{
    public string Id { get; set; } = "";
    public int SortOrder { get; set; }
    public string Title { get; set; } = "";
    public string Type { get; set; } = "";
    public string Url { get; set; } = "";
    public string Description { get; set; } = "";
    public int? SubjectId { get; set; }
    public Subject? Subject { get; set; }

    public string? LessonId { get; set; } // Mövzu/dərs adı (məsələn: "b1")
    public Lesson? Lesson { get; set; }
}