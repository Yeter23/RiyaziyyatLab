namespace RiyaziyyatLab.Models;

public class SlideInput
{
    public int? Id { get; set; }
    public string Title { get; set; } = "";
    public string Content { get; set; } = "";
    public string? ImageUrl { get; set; }
}

public class SlideDeckRequest
{
    public string Topic { get; set; } = "";
    public List<SlideInput> Slides { get; set; } = new();
}

public class SlideDeckData : SlideDeckRequest
{
    public string LessonId { get; set; } = "";
    public string LessonTitle { get; set; } = "";
    public int SubjectId { get; set; }
}