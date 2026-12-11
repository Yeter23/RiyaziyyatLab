using RiyaziyyatLab.Models;

namespace RiyaziyyatLab.Services;

public class ReviewService
{
    private readonly ContentService _content;
    private readonly ProgressService _progress;

    public ReviewService(ContentService content, ProgressService progress)
    {
        _content = content;
        _progress = progress;
    }

    public IReadOnlyList<ReviewItem> GetReviewItems()
    {
        var items = new List<ReviewItem>();

        foreach (var group in _progress.Attempts.GroupBy(a => a.QuestionId))
        {
            var last = group.Last();
            if (last.IsCorrect) continue;   // sonuncu cavab düzdürsə, təkrar lazım deyil

            var prompt = _content.GetQuestion(group.Key)?.Prompt
                      ?? _content.GetQuizQuestion(group.Key)?.Prompt;

            if (prompt is null) continue;   // sual məzmundan silinibsə, atla

            var lessonTitle = _content.GetLesson(last.LessonId)?.Title ?? last.LessonId;

            items.Add(new ReviewItem(
                group.Key,
                last.LessonId,
                lessonTitle,
                prompt,
                group.Count(a => !a.IsCorrect),
                last.At));
        }

        return items
            .OrderByDescending(i => i.WrongCount)   // ən çox səhv edilən birinci
            .ThenBy(i => i.LastAttemptAt)           // eyni sayda olanda ən köhnəsi birinci
            .ToList();
    }
}