using Microsoft.EntityFrameworkCore;
using RiyaziyyatLab.Data;
using RiyaziyyatLab.Models;

namespace RiyaziyyatLab.Services;

public class ContentService
{
    private readonly IDbContextFactory<AppDbContext> _dbFactory;

    public ContentService(IDbContextFactory<AppDbContext> dbFactory)
    {
        _dbFactory = dbFactory;
    }

    // === ASİNXRON METODLAR (Yeni frontend üçün) ===
    public async Task<List<Lesson>> GetLessonsAsync()
    {
        using var db = await _dbFactory.CreateDbContextAsync();
        return await db.Lessons.OrderBy(l => l.SortOrder).ToListAsync();
    }

    public async Task<List<Question>> GetQuestionsAsync()
    {
        using var db = await _dbFactory.CreateDbContextAsync();
        return await db.Questions.OrderBy(q => q.SortOrder).ToListAsync();
    }

    public async Task<List<QuizQuestion>> GetQuizAsync()
    {
        using var db = await _dbFactory.CreateDbContextAsync();
        return await db.QuizQuestions.OrderBy(q => q.SortOrder).ToListAsync();
    }

    public async Task<List<Material>> GetMaterialsAsync()
    {
        using var db = await _dbFactory.CreateDbContextAsync();
        return await db.Materials.OrderBy(m => m.SortOrder).ToListAsync();
    }

    public async Task<Lesson?> GetLessonByIdAsync(string id)
    {
        using var db = await _dbFactory.CreateDbContextAsync();
        return await db.Lessons.FirstOrDefaultAsync(l => l.Id == id);
    }

    // === SİNXON METODLAR (Köhnə frontend kodları üçün) ===
    public List<Lesson> GetLessons()
    {
        using var db = _dbFactory.CreateDbContext();
        return db.Lessons.OrderBy(l => l.SortOrder).ToList();
    }

    public Lesson? GetLesson(string id)
    {
        using var db = _dbFactory.CreateDbContext();
        return db.Lessons.FirstOrDefault(l => l.Id == id);
    }

    public List<string> GetCategories()
    {
        using var db = _dbFactory.CreateDbContext();
        return db.Lessons.Select(l => l.Category).Distinct().ToList();
    }

    public List<Lesson> GetLessonsByCategory(string category)
    {
        using var db = _dbFactory.CreateDbContext();
        return db.Lessons.Where(l => l.Category == category).OrderBy(l => l.SortOrder).ToList();
    }

    public List<Material> GetMaterials()
    {
        using var db = _dbFactory.CreateDbContext();
        return db.Materials.OrderBy(m => m.SortOrder).ToList();
    }

    public Question? GetQuestion(string id)
    {
        using var db = _dbFactory.CreateDbContext();
        return db.Questions.FirstOrDefault(q => q.Id == id);
    }

    public List<Question> GetQuestionsForLesson(string lessonId)
    {
        using var db = _dbFactory.CreateDbContext();
        return db.Questions.Where(q => q.LessonId == lessonId).OrderBy(q => q.SortOrder).ToList();
    }

    public List<QuizQuestion> GetQuizForLesson(string lessonId)
    {
        using var db = _dbFactory.CreateDbContext();
        return db.QuizQuestions.Where(q => q.LessonId == lessonId).OrderBy(q => q.SortOrder).ToList();
    }

    public QuizQuestion? GetQuizQuestion(string id)
    {
        using var db = _dbFactory.CreateDbContext();
        return db.QuizQuestions.FirstOrDefault(q => q.Id == id);
    }
    public async Task<List<TheoryGroup>> GetTheoryGroupsAsync()
    {
        using var db = await _dbFactory.CreateDbContextAsync();
        return await db.TheoryGroups.Include(t => t.Items).ToListAsync();
    }
}