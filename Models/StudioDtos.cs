namespace RiyaziyyatLab.Models;

public class LessonInfoRequest
{
    public int SubjectId { get; set; }
    public string Title { get; set; } = "";
    public string Topic { get; set; } = "";
    public string Description { get; set; } = "";
}

public class ExercisesRequest
{
    public List<ExerciseInput> Exercises { get; set; } = new();
}