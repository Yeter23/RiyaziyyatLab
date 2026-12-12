using Microsoft.EntityFrameworkCore;
using RiyaziyyatLab.Data;
using RiyaziyyatLab.Models;

namespace RiyaziyyatLab.Services;

public class ProgressSummary
{
    public int TotalAttempts { get; set; }
    public int CorrectAttempts { get; set; }
    public double Accuracy => TotalAttempts == 0 ? 0 : (double)CorrectAttempts / TotalAttempts * 100;
    public int CompletedLessons { get; set; }
}

public class ProgressService
{
    private readonly IDbContextFactory<AppDbContext> _dbFactory;
    private readonly List<Attempt> _attempts = new();
    private bool _isLoaded = false;

    public ProgressService(IDbContextFactory<AppDbContext> dbFactory)
    {
        _dbFactory = dbFactory;
    }

    public List<Attempt> Attempts => _attempts;

    public async Task EnsureLoadedAsync()
    {
        if (_isLoaded) return;
        using var db = await _dbFactory.CreateDbContextAsync();
        _attempts.Clear();
        _attempts.AddRange(await db.Attempts.ToListAsync());
        _isLoaded = true;
    }

    public async Task RecordAttemptAsync(string questionId, string userAnswer, bool isCorrect, string lessonId = "")
    {
        var attempt = new Attempt
        {
            QuestionId = questionId,
            IsCorrect = isCorrect,
            At = DateTime.Now,
            LessonId = lessonId
        };

        _attempts.Add(attempt);

        using var db = await _dbFactory.CreateDbContextAsync();
        db.Attempts.Add(attempt);
        await db.SaveChangesAsync();
    }

    public async Task<ProgressSummary> GetSummaryAsync()
    {
        using var db = await _dbFactory.CreateDbContextAsync();
        var allAttempts = await db.Attempts.ToListAsync();
        return new ProgressSummary
        {
            TotalAttempts = allAttempts.Count,
            CorrectAttempts = allAttempts.Count(a => a.IsCorrect),
            CompletedLessons = await db.CompletedLessons.CountAsync()
        };
    }

    // Köhnə frontend üçün sinxron versiya
    public ProgressSummary GetSummary()
    {
        return new ProgressSummary
        {
            TotalAttempts = _attempts.Count,
            CorrectAttempts = _attempts.Count(a => a.IsCorrect),
            CompletedLessons = 0
        };
    }

    public async Task<List<string>> GetWrongQuestionIdsAsync()
    {
        using var db = await _dbFactory.CreateDbContextAsync();
        return await db.Attempts.Where(a => !a.IsCorrect).Select(a => a.QuestionId).Distinct().ToListAsync();
    }

    public List<string> GetWrongQuestionIds()
    {
        return _attempts.Where(a => !a.IsCorrect).Select(a => a.QuestionId).Distinct().ToList();
    }

    public async Task ResetAsync()
    {
        _attempts.Clear();
        using var db = await _dbFactory.CreateDbContextAsync();
        db.Attempts.RemoveRange(db.Attempts);
        db.CompletedLessons.RemoveRange(db.CompletedLessons);
        await db.SaveChangesAsync();
    }

    public async Task<bool> IsLessonCompletedAsync(string lessonId)
    {
        using var db = await _dbFactory.CreateDbContextAsync();
        return await db.CompletedLessons.AnyAsync(c => c.LessonId == lessonId);
    }

    public bool IsLessonCompleted(string lessonId)
    {
        using var db = _dbFactory.CreateDbContext();
        return db.CompletedLessons.Any(c => c.LessonId == lessonId);
    }

    public async Task MarkLessonCompletedAsync(string lessonId)
    {
        using var db = await _dbFactory.CreateDbContextAsync();
        if (await db.CompletedLessons.AnyAsync(c => c.LessonId == lessonId)) return;
        db.CompletedLessons.Add(new CompletedLesson { LessonId = lessonId, CompletedAt = DateTime.Now });
        await db.SaveChangesAsync();
    }
    // İstifadəçinin kateqoriya üzrə nəticələri
    public async Task<Dictionary<string, int>> GetCorrectAnswersByCategoryAsync()
    {
        using var db = await _dbFactory.CreateDbContextAsync();
        var attempts = await db.Attempts
            .Include(a => a.Question)
            .Where(a => a.IsCorrect)
            .ToListAsync();

        return attempts
            .GroupBy(a => a.Question.Category)
            .ToDictionary(g => g.Key, g => g.Count());
    }

    // Ən çox səhv edilən suallar (Top 5)
    public async Task<List<string>> GetMostWrongQuestionsAsync()
    {
        using var db = await _dbFactory.CreateDbContextAsync();
        var wrongAttempts = await db.Attempts
            .Where(a => !a.IsCorrect)
            .GroupBy(a => a.QuestionId)
            .OrderByDescending(g => g.Count())
            .Take(5)
            .Select(g => g.Key)
            .ToListAsync();

        return wrongAttempts;
    }

    // İstifadəçinin ümumi düzgün cavab faizi
    public async Task<double> GetOverallAccuracyAsync()
    {
        using var db = await _dbFactory.CreateDbContextAsync();
        var total = await db.Attempts.CountAsync();
        if (total == 0) return 0;

        var correct = await db.Attempts.CountAsync(a => a.IsCorrect);
        return (double)correct / total * 100;
    }
}