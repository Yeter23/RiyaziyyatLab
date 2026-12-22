namespace RiyaziyyatLab.Models;

public class Slide
{
    public int Id { get; set; }
    public string LessonId { get; set; } = "";
    public Lesson? Lesson { get; set; }
    public int SortOrder { get; set; }
    public string Title { get; set; } = "";
    public string Content { get; set; } = "";    // riyazi işarələr: $...$
    public string? ImageUrl { get; set; }        // uploads/slides/xxxx.png
}