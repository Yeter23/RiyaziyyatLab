using System.Text.Json.Serialization;

namespace RiyaziyyatLab.Models;

public class QuizQuestion
{
    public string Id { get; set; } = "";
    public int SortOrder { get; set; }

    [JsonPropertyName("lesson")]
    public string LessonId { get; set; } = "";

    public string Prompt { get; set; } = "";
    public List<string> Options { get; set; } = new();
    public int Correct { get; set; }
    public string Explanation { get; set; } = "";
    public int? SubjectId { get; set; }
    public Subject? Subject { get; set; }
   
}