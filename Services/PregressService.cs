using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using RiyaziyyatLab.Models;

namespace RiyaziyyatLab.Services;

public class ProgressService
{
    private const string StorageKey = "riyaziyyat-progress";

    private readonly ProtectedLocalStorage _storage;
    private readonly List<Attempt> _attempts = new();
    private readonly HashSet<string> _completedLessons = new();
    private bool _loaded;

    public ProgressService(ProtectedLocalStorage storage)
    {
        _storage = storage;
    }

    public IReadOnlyList<Attempt> Attempts => _attempts;

    // Brauzerdən saxlanmış tərəqqini bir dəfə yükləyir
    public async Task EnsureLoadedAsync()
    {
        if (_loaded) return;

        try
        {
            var result = await _storage.GetAsync<ProgressState>(StorageKey);

            if (result.Success && result.Value is not null)
            {
                _attempts.AddRange(result.Value.Attempts);
                foreach (var id in result.Value.CompletedLessons)
                    _completedLessons.Add(id);
            }

            _loaded = true;
        }
        catch
        {
            // Brauzerə hələ çatmaq olmur (prerender) və ya saxlanmış məlumat oxunmur.
            // _loaded false qalır, sonra yenidən cəhd olunacaq.
        }
    }

    public async Task RecordAttemptAsync(string questionId, string lessonId, bool isCorrect)
    {
        await EnsureLoadedAsync();
        _attempts.Add(new Attempt(questionId, lessonId, isCorrect, DateTime.Now));
        await SaveAsync();
    }

    public async Task MarkLessonCompletedAsync(string lessonId)
    {
        await EnsureLoadedAsync();
        _completedLessons.Add(lessonId);
        await SaveAsync();
    }

    public async Task ResetAsync()
    {
        _attempts.Clear();
        _completedLessons.Clear();
        _loaded = true;
        await _storage.DeleteAsync(StorageKey);
    }

    public bool IsLessonCompleted(string lessonId) => _completedLessons.Contains(lessonId);

    public ProgressSummary GetSummary() =>
        new(_attempts.Count, _attempts.Count(a => a.IsCorrect), _completedLessons.Count);

    public IReadOnlyList<string> GetWrongQuestionIds() =>
        _attempts
            .GroupBy(a => a.QuestionId)
            .Where(g => !g.Last().IsCorrect)
            .Select(g => g.Key)
            .ToList();

    private async Task SaveAsync()
    {
        var state = new ProgressState
        {
            Attempts = _attempts.ToList(),
            CompletedLessons = _completedLessons.ToList()
        };

        await _storage.SetAsync(StorageKey, state);
    }
}