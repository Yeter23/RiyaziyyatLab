using System.Text.Json.Serialization;

namespace RiyaziyyatLab.Models;

public class Question
{
    public string Id { get; set; } = "";
    public int SortOrder { get; set; }
    public string Category { get; set; } = "";
    public string Prompt { get; set; } = "";
    public string Answer { get; set; } = "";
    public List<string> Steps { get; set; } = new();
    public string Source { get; set; } = "";

    [JsonPropertyName("lesson")]
    public string LessonId { get; set; } = "";
}