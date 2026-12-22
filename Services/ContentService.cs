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
    public async Task<List<QuizQuestion>> GetQuizBySubjectAsync(int subjectId)
    {
        using var db = await _dbFactory.CreateDbContextAsync();
        return await db.QuizQuestions
            .Where(q => q.SubjectId == subjectId)
            .OrderBy(q => q.SortOrder)
            .ToListAsync();
    }

    public async Task<List<TheoryGroup>> GetTheoryGroupsBySubjectAsync(int subjectId)
    {
        using var db = await _dbFactory.CreateDbContextAsync();
        return await db.TheoryGroups
            .Where(t => t.SubjectId == subjectId)
            .Include(t => t.Items)
            .ToListAsync();
    }

    public async Task<List<Exercise>> GetExercisesBySubjectAsync(int subjectId)
    {
        using var db = await _dbFactory.CreateDbContextAsync();
        return await db.Exercises
            .AsNoTracking()
            .Include(e => e.Lesson)
            .Where(e => e.SubjectId == subjectId)
            .OrderBy(e => e.Lesson != null ? e.Lesson.SortOrder : int.MaxValue)
            .ThenBy(e => e.SortOrder)
            .ToListAsync();
    }
    public async Task<List<Subject>> GetSubjectsAsync()
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        return await db.Subjects.OrderBy(s => s.Name).ToListAsync();
    }
    public async Task<List<Subject>> GetActiveSubjectsAsync()
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        return await db.Subjects
            .AsNoTracking()
            .Where(s => s.IsActive)
            .OrderBy(s => s.Name)
            .ToListAsync();
    }
    // Fənnə aid materialları gətirir

    public async Task<List<Material>> GetMaterialsBySubjectAsync(int subjectId)
    {
        using var db = await _dbFactory.CreateDbContextAsync();
        return await db.Materials
            .AsNoTracking()
            .Include(m => m.Lesson)
            .Where(m => m.SubjectId == subjectId)
            .OrderBy(m => m.SortOrder)
            .ToListAsync();
    }

    // Dərsə aid materialları gətirir
    public async Task<List<Material>> GetMaterialsByLessonAsync(string lessonId)
    {
        using var db = await _dbFactory.CreateDbContextAsync();
        return await db.Materials
            .Where(m => m.LessonId == lessonId)
            .OrderBy(m => m.SortOrder)
            .ToListAsync();
    }
    public async Task<List<Slide>> GetSlidesByLessonAsync(string lessonId)
    {
        using var db = await _dbFactory.CreateDbContextAsync();
        return await db.Slides
            .AsNoTracking()
            .Where(s => s.LessonId == lessonId)
            .OrderBy(s => s.SortOrder)
            .ToListAsync();
    }

    // Fənnin hansı dərslərində slayd olduğunu qaytarır
    public async Task<HashSet<string>> GetLessonIdsWithSlidesAsync(int subjectId)
    {
        using var db = await _dbFactory.CreateDbContextAsync();
        var ids = await db.Slides
            .Where(s => s.Lesson!.SubjectId == subjectId)
            .Select(s => s.LessonId)
            .Distinct()
            .ToListAsync();
        return ids.ToHashSet();
    }
    // Tələbə siyahısı üçün: yalnız aktiv fənlər, say bazadan hesablanır
    public async Task<List<SubjectListItem>> GetActiveSubjectCardsAsync()
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        return await db.Subjects
            .AsNoTracking()
            .Where(s => s.IsActive)
            .OrderBy(s => s.Name)
            .Select(s => new SubjectListItem
            {
                Id = s.Id,
                Name = s.Name,
                Description = s.Description,
                Icon = s.Icon,
                Category = s.Category,
                IsActive = s.IsActive,
                LessonCount = db.Lessons.Count(l => l.SubjectId == s.Id),
                MaterialCount = db.Materials.Count(m => m.SubjectId == s.Id)
            })
            .ToListAsync();
    }

    // Fənnə bağlı olmayan (köhnə) dərslər görünür, passiv fənnin dərsləri görünmür
    public async Task<bool> IsLessonVisibleAsync(Lesson lesson)
    {
        if (lesson.SubjectId == null) return true;

        await using var db = await _dbFactory.CreateDbContextAsync();
        return await db.Subjects.AnyAsync(s => s.Id == lesson.SubjectId && s.IsActive);
    }

    public async Task<List<Lesson>> GetVisibleLessonsAsync()
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        return await db.Lessons
            .AsNoTracking()
            .Where(l => l.SubjectId == null || l.Subject!.IsActive)
            .OrderBy(l => l.SortOrder)
            .ToListAsync();
    }

    public async Task<List<Exercise>> GetExercisesByLessonAsync(string lessonId)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        return await db.Exercises
            .AsNoTracking()
            .Where(e => e.LessonId == lessonId)
            .OrderBy(e => e.SortOrder)
            .ToListAsync();
    }
}