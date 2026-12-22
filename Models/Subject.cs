
namespace RiyaziyyatLab.Models;

public class Subject
{
    public int Id { get; set; }  // BU SƏTİR MÜTLƏQ OLMALIDIR
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public int LessonCount { get; set; } = 0;
    public int MaterialCount { get; set; } = 0;

    public List<Lesson> Lessons { get; set; } = new();
    public List<Exercise> Exercises { get; set; } = new();
    public List<QuizQuestion> Quizzes { get; set; } = new();
    public List<TheoryGroup> TheoryGroups { get; set; } = new();
}