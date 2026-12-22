namespace RiyaziyyatLab.Models;

public class ExerciseInput
{
    public int? Id { get; set; }
    public string Title { get; set; } = "";
    public string Content { get; set; } = "";        // riyazi işarələr: $...$
    public string CorrectAnswer { get; set; } = "";
    public string Solution { get; set; } = "";
}

public class LessonEditorRequest
{
    public int SubjectId { get; set; }
    public string Title { get; set; } = "";          // Dərsin adı
    public string Topic { get; set; } = "";          // Mövzunun adı
    public string Description { get; set; } = "";
    public List<ExerciseInput> Exercises { get; set; } = new();
}

public class LessonEditorData : LessonEditorRequest
{
    public string Id { get; set; } = "";
}