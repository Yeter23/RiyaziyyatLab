using System.Text.Json;
using RiyaziyyatLab.Models;

namespace RiyaziyyatLab.Services;

public class ContentService
{
    private readonly ContentRoot _content;

    public ContentService(IWebHostEnvironment env)
    {
        var path = Path.Combine(env.ContentRootPath, "Data", "riyaziyyat-content.json");
        var json = File.ReadAllText(path);

        _content = JsonSerializer.Deserialize<ContentRoot>(json,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? new ContentRoot();
    }

    public IReadOnlyList<Lesson> GetLessons() => _content.Lessons;

    public Lesson? GetLesson(string id) =>
        _content.Lessons.FirstOrDefault(l => l.Id == id);

    public IEnumerable<string> GetCategories() =>
        _content.Lessons.Select(l => l.Category).Distinct();
    public Question? GetQuestion(string id) =>
    _content.Questions.FirstOrDefault(q => q.Id == id);

    public QuizQuestion? GetQuizQuestion(string id) =>
        _content.Quiz.FirstOrDefault(q => q.Id == id);

    public IEnumerable<Lesson> GetLessonsByCategory(string category) =>
        _content.Lessons.Where(l => l.Category == category);

    public IEnumerable<Question> GetQuestionsForLesson(string lessonId) =>
        _content.Questions.Where(q => q.LessonId == lessonId);

    public IEnumerable<QuizQuestion> GetQuizForLesson(string lessonId) =>
        _content.Quiz.Where(q => q.LessonId == lessonId);

    public IReadOnlyList<Material> GetMaterials() => _content.Materials;

    public IReadOnlyList<TheoryGroup> GetTheory() => _content.Theory;
}
