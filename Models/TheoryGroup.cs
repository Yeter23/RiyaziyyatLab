using System.Text.Json.Serialization;

namespace RiyaziyyatLab.Models;

public class TheoryGroup
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public List<TheoryItem> Items { get; set; } = new();
}

public class TheoryItem
{
    public int Id { get; set; }
    public string Title { get; set; } = "";

    [JsonPropertyName("lesson")]
    public string LessonId { get; set; } = "";
}