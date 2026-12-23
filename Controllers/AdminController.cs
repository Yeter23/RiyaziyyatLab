using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RiyaziyyatLab.Data;
using RiyaziyyatLab.Models;
using System.Text.RegularExpressions;

namespace RiyaziyyatLab.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin,Teacher")]
public class AdminController : ControllerBase
{
    private const long MaxUploadBytes = 15 * 1024 * 1024;

    private readonly IDbContextFactory<AppDbContext> _dbFactory;
    private readonly IWebHostEnvironment _env;

    public AdminController(IDbContextFactory<AppDbContext> dbFactory, IWebHostEnvironment env)
    {
        _dbFactory = dbFactory;
        _env = env;
    }

    // Sual və test id-ləri bir-biri ilə toqquşmasın (ReviewService id ilə axtarır)
    private static async Task<bool> IdTakenAsync(AppDbContext db, string id) =>
        await db.Questions.AnyAsync(q => q.Id == id) ||
        await db.QuizQuestions.AnyAsync(q => q.Id == id);
    // === DƏRS + ÇALIŞMA REDAKTORU ===

    [HttpGet("lesson-editor/{id}")]
    public async Task<IActionResult> GetLessonEditor(string id)
    {
        using var db = await _dbFactory.CreateDbContextAsync();
        var lesson = await db.Lessons.AsNoTracking().FirstOrDefaultAsync(l => l.Id == id);
        if (lesson == null) return NotFound("Dərs tapılmadı.");

        var exercises = await db.Exercises
            .AsNoTracking()
            .Where(e => e.LessonId == id)
            .OrderBy(e => e.SortOrder)
            .Select(e => new ExerciseInput
            {
                Id = e.Id,
                Title = e.Title,
                Content = e.Content,
                CorrectAnswer = e.CorrectAnswer,
                Solution = e.Solution
            })
            .ToListAsync();

        return Ok(new LessonEditorData
        {
            Id = lesson.Id,
            SubjectId = lesson.SubjectId ?? 0,
            Title = lesson.Title,
            Topic = lesson.Topic,
            Description = lesson.Description,
            Exercises = exercises
        });
    }

    [HttpPost("lesson-editor")]
    public async Task<IActionResult> CreateLessonEditor([FromBody] LessonEditorRequest req)
    {
        var error = ValidateLessonEditor(req);
        if (error != null) return BadRequest(error);

        using var db = await _dbFactory.CreateDbContextAsync();

        var subject = await db.Subjects.AsNoTracking().FirstOrDefaultAsync(s => s.Id == req.SubjectId);
        if (subject == null) return BadRequest("Fənn seçilməyib və ya mövcud deyil.");

        var lesson = new Lesson
        {
            Id = "d-" + Guid.NewGuid().ToString("N")[..8],
            Title = req.Title,
            Topic = req.Topic,
            Description = req.Description,
            Category = subject.Name,
            SubjectId = subject.Id,
            SortOrder = (await db.Lessons.MaxAsync(l => (int?)l.SortOrder) ?? -1) + 1
        };
        db.Lessons.Add(lesson);

        for (var i = 0; i < req.Exercises.Count; i++)
        {
            var e = new Exercise();
            ApplyExercise(e, req.Exercises[i], i, subject.Id, lesson.Id);
            db.Exercises.Add(e);
        }

        await db.SaveChangesAsync();
        return Ok(new { message = "Dərs yadda saxlanıldı.", id = lesson.Id });
    }

    [HttpPut("lesson-editor/{id}")]
    public async Task<IActionResult> UpdateLessonEditor(string id, [FromBody] LessonEditorRequest req)
    {
        var error = ValidateLessonEditor(req);
        if (error != null) return BadRequest(error);

        using var db = await _dbFactory.CreateDbContextAsync();

        var lesson = await db.Lessons.FindAsync(id);
        if (lesson == null) return NotFound("Dərs tapılmadı.");

        var subject = await db.Subjects.AsNoTracking().FirstOrDefaultAsync(s => s.Id == req.SubjectId);
        if (subject == null) return BadRequest("Fənn seçilməyib və ya mövcud deyil.");

        var existing = await db.Exercises.Where(e => e.LessonId == id).ToListAsync();
        var existingIds = existing.Select(e => e.Id).ToHashSet();

        if (req.Exercises.Any(x => x.Id != null && !existingIds.Contains(x.Id.Value)))
            return BadRequest("Çalışmalardan biri bu dərsə aid deyil.");

        lesson.Title = req.Title;
        lesson.Topic = req.Topic;
        lesson.Description = req.Description;
        lesson.SubjectId = subject.Id;

        // Siyahıdan çıxarılan çalışmalar silinir
        var keep = req.Exercises.Where(x => x.Id != null).Select(x => x.Id!.Value).ToHashSet();
        db.Exercises.RemoveRange(existing.Where(e => !keep.Contains(e.Id)));

        for (var i = 0; i < req.Exercises.Count; i++)
        {
            var x = req.Exercises[i];
            if (x.Id != null)
            {
                var e = existing.First(e => e.Id == x.Id.Value);
                ApplyExercise(e, x, i, subject.Id, lesson.Id);
            }
            else
            {
                var e = new Exercise();
                ApplyExercise(e, x, i, subject.Id, lesson.Id);
                db.Exercises.Add(e);
            }
        }

        await db.SaveChangesAsync();
        return Ok(new { message = "Dərs yeniləndi.", id = lesson.Id });
    }

    private static void ApplyExercise(Exercise e, ExerciseInput x, int order, int subjectId, string lessonId)
    {
        e.Title = x.Title;
        e.Content = x.Content;
        e.CorrectAnswer = x.CorrectAnswer;
        e.Solution = x.Solution;
        e.SortOrder = order;
        e.SubjectId = subjectId;
        e.LessonId = lessonId;
    }

    private static string? ValidateLessonEditor(LessonEditorRequest req)
    {
        req.Title = req.Title?.Trim() ?? "";
        req.Topic = req.Topic?.Trim() ?? "";
        req.Description = req.Description?.Trim() ?? "";
        req.Exercises ??= new();

        if (req.Title.Length == 0 || req.Title.Length > 200)
            return "Dərsin adı 1-200 simvol olmalıdır.";
        if (req.Topic.Length == 0 || req.Topic.Length > 200)
            return "Mövzunun adı 1-200 simvol olmalıdır.";
        if (req.Description.Length > 2000)
            return "Təsvir 2000 simvoldan uzun ola bilməz.";
        if (req.Exercises.Count > 100)
            return "Bir dərsə ən çox 100 çalışma əlavə etmək olar.";

        for (var i = 0; i < req.Exercises.Count; i++)
        {
            var x = req.Exercises[i];
            x.Title = x.Title?.Trim() ?? "";
            x.Content = x.Content?.Trim() ?? "";
            x.CorrectAnswer = x.CorrectAnswer?.Trim() ?? "";
            x.Solution = x.Solution?.Trim() ?? "";

            var n = i + 1;
            if (x.Content.Length == 0) return $"{n}-ci çalışmanın mətni boşdur.";
            if (x.Title.Length > 200) return $"{n}-ci çalışmanın başlığı çox uzundur.";
            if (x.Content.Length > 5000) return $"{n}-ci çalışmanın mətni çox uzundur.";
            if (x.CorrectAnswer.Length > 1000) return $"{n}-ci çalışmanın cavabı çox uzundur.";
            if (x.Solution.Length > 5000) return $"{n}-ci çalışmanın həlli çox uzundur.";
        }

        return null;
    }

    // === DƏRSLƏR ===
    // === FƏNNLƏR ===

    [HttpGet("subjects")]
    public async Task<IActionResult> GetSubjects()
    {
        using var db = await _dbFactory.CreateDbContextAsync();
        var list = await db.Subjects
            .AsNoTracking()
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

        return Ok(list);
    }

    [HttpPost("subjects")]
    public async Task<IActionResult> AddSubject([FromBody] SubjectRequest req)
    {
        var error = NormalizeAndValidate(req);
        if (error != null) return BadRequest(error);

        using var db = await _dbFactory.CreateDbContextAsync();

        if (await db.Subjects.AnyAsync(s => s.Name == req.Name))
            return Conflict("Bu adlı fənn artıq mövcuddur.");

        var subject = new Subject
        {
            IsActive = req.IsActive,
            Name = req.Name,
            Description = req.Description,
            Icon = req.Icon,
            Category = req.Category

        };

        db.Subjects.Add(subject);
        await db.SaveChangesAsync();
        return Ok(new { message = "Fənn əlavə edildi.", id = subject.Id });
    }

    [HttpPut("subjects/{id:int}")]
    public async Task<IActionResult> UpdateSubject(int id, [FromBody] SubjectRequest req)
    {
        var error = NormalizeAndValidate(req);
        if (error != null) return BadRequest(error);

        using var db = await _dbFactory.CreateDbContextAsync();
        var subject = await db.Subjects.FindAsync(id);
        if (subject == null) return NotFound("Fənn tapılmadı.");

        if (await db.Subjects.AnyAsync(s => s.Name == req.Name && s.Id != id))
            return Conflict("Bu adlı fənn artıq mövcuddur.");

        subject.Name = req.Name;
        subject.Description = req.Description;
        subject.Icon = req.Icon;
        subject.Category = req.Category;
        subject.IsActive = req.IsActive;

        await db.SaveChangesAsync();
        return Ok(new { message = "Fənn yeniləndi." });
    }

    [HttpDelete("subjects/{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteSubject(int id)
    {
        using var db = await _dbFactory.CreateDbContextAsync();
        var subject = await db.Subjects.FindAsync(id);
        if (subject == null) return NotFound("Fənn tapılmadı.");

        // İçində məzmun olan fənni təsadüfən silməyək
        var hasContent =
            await db.Lessons.AnyAsync(l => l.SubjectId == id) ||
            await db.Materials.AnyAsync(m => m.SubjectId == id) ||
            await db.Exercises.AnyAsync(e => e.SubjectId == id) ||
            await db.QuizQuestions.AnyAsync(q => q.SubjectId == id) ||
            await db.TheoryGroups.AnyAsync(t => t.SubjectId == id);

        if (hasContent)
            return Conflict("Bu fənnə dərs, material və ya digər məzmun bağlıdır. Əvvəl onları başqa fənnə köçürün və ya silin.");

        db.Subjects.Remove(subject);
        await db.SaveChangesAsync();
        return Ok(new { message = "Fənn silindi." });
    }

    private static string? NormalizeAndValidate(SubjectRequest req)
    {
        req.Name = req.Name?.Trim() ?? "";
        req.Category = req.Category?.Trim() ?? "";
        req.Description = req.Description?.Trim() ?? "";
        req.Icon = req.Icon?.Trim() ?? "";

        if (req.Name.Length == 0 || req.Name.Length > 150)
            return "Fənnin adı 1-150 simvol olmalıdır.";
        if (req.Category.Length > 100)
            return "Kateqoriya 100 simvoldan uzun ola bilməz.";
        if (req.Description.Length > 1000)
            return "Təsvir 1000 simvoldan uzun ola bilməz.";
        if (req.Icon.Length > 16)
            return "İkon 16 simvoldan uzun ola bilməz.";
        return null;
    }

    [HttpPost("lessons")]
    public async Task<IActionResult> AddLesson([FromBody] Lesson lesson)
    {
        lesson.Id = lesson.Id?.Trim() ?? "";
        if (lesson.Id.Length == 0 || string.IsNullOrWhiteSpace(lesson.Title))
            return BadRequest("ID və başlıq boş ola bilməz.");

        using var db = await _dbFactory.CreateDbContextAsync();
        if (lesson.SubjectId != null && !await db.Subjects.AnyAsync(s => s.Id == lesson.SubjectId))
            return BadRequest("Belə fənn mövcud deyil.");

        if (await db.Lessons.AnyAsync(l => l.Id == lesson.Id))
            return Conflict("Bu ID artıq mövcuddur.");

        lesson.SortOrder = (await db.Lessons.MaxAsync(l => (int?)l.SortOrder) ?? -1) + 1;

        db.Lessons.Add(lesson);
        await db.SaveChangesAsync();
        return Ok(new { message = "Dərs əlavə edildi.", id = lesson.Id });
    }

    [HttpPut("lessons/{id}")]
    public async Task<IActionResult> UpdateLesson(string id, [FromBody] Lesson updated)
    {
        using var db = await _dbFactory.CreateDbContextAsync();
        var lesson = await db.Lessons.FindAsync(id);
        if (lesson == null) return NotFound("Dərs tapılmadı.");

        lesson.Title = updated.Title;
        lesson.Description = updated.Description;
        lesson.Formula = updated.Formula;
        lesson.Category = updated.Category;
        lesson.Steps = updated.Steps ?? new();
        lesson.Example = updated.Example ?? new();
        lesson.Source = updated.Source;
        lesson.Refs = updated.Refs ?? new();
        if (updated.SubjectId != null && !await db.Subjects.AnyAsync(s => s.Id == updated.SubjectId))
            return BadRequest("Belə fənn mövcud deyil.");
        lesson.SubjectId = updated.SubjectId;

        await db.SaveChangesAsync();
        return Ok(new { message = "Dərs yeniləndi." });
    }
    [HttpPut("lessons/{id}/subject")]
    public async Task<IActionResult> SetLessonSubject(string id, [FromBody] SetSubjectRequest req)
    {
        using var db = await _dbFactory.CreateDbContextAsync();
        var lesson = await db.Lessons.FindAsync(id);
        if (lesson == null) return NotFound("Dərs tapılmadı.");

        if (req.SubjectId != null && !await db.Subjects.AnyAsync(s => s.Id == req.SubjectId))
            return BadRequest("Belə fənn mövcud deyil.");

        lesson.SubjectId = req.SubjectId;
        await db.SaveChangesAsync();
        return Ok(new { message = "Dərs fənnə bağlandı." });
    }

    [HttpDelete("lessons/{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteLesson(string id)
    {
        using var db = await _dbFactory.CreateDbContextAsync();
        var lesson = await db.Lessons.FindAsync(id);
        if (lesson == null) return NotFound("Dərs tapılmadı.");

        db.Lessons.Remove(lesson);
        await db.SaveChangesAsync();
        return Ok(new { message = "Dərs silindi." });
    }

    // === SUALLAR ===

    [HttpPost("questions")]
    public async Task<IActionResult> AddQuestion([FromBody] Question question)
    {
        question.Id = question.Id?.Trim() ?? "";
        if (question.Id.Length == 0 || string.IsNullOrWhiteSpace(question.Prompt))
            return BadRequest("ID və sual boş ola bilməz.");

        using var db = await _dbFactory.CreateDbContextAsync();

        if (!await db.Lessons.AnyAsync(l => l.Id == question.LessonId))
            return BadRequest("Belə dərs mövcud deyil.");

        if (await IdTakenAsync(db, question.Id))
            return Conflict("Bu ID artıq mövcuddur.");

        question.SortOrder = (await db.Questions.MaxAsync(q => (int?)q.SortOrder) ?? -1) + 1;

        db.Questions.Add(question);
        await db.SaveChangesAsync();
        return Ok(new { message = "Sual əlavə edildi.", id = question.Id });
    }

    [HttpPut("questions/{id}")]
    public async Task<IActionResult> UpdateQuestion(string id, [FromBody] Question updated)
    {
        using var db = await _dbFactory.CreateDbContextAsync();
        var question = await db.Questions.FindAsync(id);
        if (question == null) return NotFound("Sual tapılmadı.");

        if (!await db.Lessons.AnyAsync(l => l.Id == updated.LessonId))
            return BadRequest("Belə dərs mövcud deyil.");

        question.Prompt = updated.Prompt;
        question.Answer = updated.Answer;
        question.Category = updated.Category;
        question.LessonId = updated.LessonId;
        question.Steps = updated.Steps ?? new();

        await db.SaveChangesAsync();
        return Ok(new { message = "Sual yeniləndi." });
    }

    [HttpDelete("questions/{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteQuestion(string id)
    {
        using var db = await _dbFactory.CreateDbContextAsync();
        var question = await db.Questions.FindAsync(id);
        if (question == null) return NotFound("Sual tapılmadı.");

        db.Questions.Remove(question);
        await db.SaveChangesAsync();
        return Ok(new { message = "Sual silindi." });
    }

    // === TESTLƏR ===

    [HttpPost("quizzes")]
    public async Task<IActionResult> AddQuiz([FromBody] QuizQuestion quiz)
    {
        quiz.Id = quiz.Id?.Trim() ?? "";
        if (quiz.Id.Length == 0 || string.IsNullOrWhiteSpace(quiz.Prompt))
            return BadRequest("ID və sual boş ola bilməz.");

        if (quiz.Options == null || quiz.Options.Count < 2 || quiz.Options.Any(string.IsNullOrWhiteSpace))
            return BadRequest("Ən azı 2 boş olmayan variant lazımdır.");

        if (quiz.Correct < 0 || quiz.Correct >= quiz.Options.Count)
            return BadRequest("Düzgün cavabın indeksi variantlar daxilində olmalıdır.");

        using var db = await _dbFactory.CreateDbContextAsync();

        if (!await db.Lessons.AnyAsync(l => l.Id == quiz.LessonId))
            return BadRequest("Belə dərs mövcud deyil.");

        if (await IdTakenAsync(db, quiz.Id))
            return Conflict("Bu ID artıq mövcuddur.");

        quiz.SortOrder = (await db.QuizQuestions.MaxAsync(q => (int?)q.SortOrder) ?? -1) + 1;

        db.QuizQuestions.Add(quiz);
        await db.SaveChangesAsync();
        return Ok(new { message = "Test əlavə edildi.", id = quiz.Id });
    }

    [HttpDelete("quizzes/{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteQuiz(string id)
    {
        using var db = await _dbFactory.CreateDbContextAsync();
        var quiz = await db.QuizQuestions.FindAsync(id);
        if (quiz == null) return NotFound("Test tapılmadı.");

        db.QuizQuestions.Remove(quiz);
        await db.SaveChangesAsync();
        return Ok(new { message = "Test silindi." });

    }
    // === DƏRS STUDİYASI ===

    [HttpPost("studio/lessons")]
    public async Task<IActionResult> CreateStudioLesson([FromBody] LessonInfoRequest req)
    {
        var error = ValidateLessonInfo(req);
        if (error != null) return BadRequest(error);

        using var db = await _dbFactory.CreateDbContextAsync();

        var subject = await db.Subjects.AsNoTracking().FirstOrDefaultAsync(s => s.Id == req.SubjectId);
        if (subject == null) return BadRequest("Fənn seçilməyib və ya mövcud deyil.");

        var lesson = new Lesson
        {
            Id = "d-" + Guid.NewGuid().ToString("N")[..8],
            Title = req.Title,
            Topic = req.Topic,
            Description = req.Description,
            Category = subject.Name,
            SubjectId = subject.Id,
            SortOrder = (await db.Lessons.MaxAsync(l => (int?)l.SortOrder) ?? -1) + 1
        };

        db.Lessons.Add(lesson);
        await db.SaveChangesAsync();
        return Ok(new { message = "Dərs yadda saxlanıldı.", id = lesson.Id });
    }

    [HttpPut("studio/lessons/{id}")]
    public async Task<IActionResult> UpdateStudioLesson(string id, [FromBody] LessonInfoRequest req)
    {
        var error = ValidateLessonInfo(req);
        if (error != null) return BadRequest(error);

        using var db = await _dbFactory.CreateDbContextAsync();

        var lesson = await db.Lessons.FindAsync(id);
        if (lesson == null) return NotFound("Dərs tapılmadı.");

        var subject = await db.Subjects.AsNoTracking().FirstOrDefaultAsync(s => s.Id == req.SubjectId);
        if (subject == null) return BadRequest("Fənn seçilməyib və ya mövcud deyil.");

        var subjectChanged = lesson.SubjectId != subject.Id;

        lesson.Title = req.Title;
        lesson.Topic = req.Topic;
        lesson.Description = req.Description;
        lesson.SubjectId = subject.Id;
        if (subjectChanged) lesson.Category = subject.Name;

        await db.SaveChangesAsync();

        // Fənn dəyişibsə, dərsə bağlı məzmun da yeni fənnə keçir
        if (subjectChanged)
        {
            int? sid = subject.Id;
            await db.Exercises.Where(e => e.LessonId == id)
                .ExecuteUpdateAsync(s => s.SetProperty(e => e.SubjectId, sid));
            await db.QuizQuestions.Where(q => q.LessonId == id)
                .ExecuteUpdateAsync(s => s.SetProperty(q => q.SubjectId, sid));
            await db.Materials.Where(m => m.LessonId == id)
                .ExecuteUpdateAsync(s => s.SetProperty(m => m.SubjectId, sid));
        }

        return Ok(new { message = "Dərs yeniləndi.", id });
    }

    // Yalnız çalışmaları saxlayır, dərsin başqa məzmununa toxunmur
    [HttpPut("studio/lessons/{id}/exercises")]
    public async Task<IActionResult> SaveStudioExercises(string id, [FromBody] ExercisesRequest req)
    {
        var error = ValidateExerciseList(req);
        if (error != null) return BadRequest(error);

        using var db = await _dbFactory.CreateDbContextAsync();

        var lesson = await db.Lessons.AsNoTracking().FirstOrDefaultAsync(l => l.Id == id);
        if (lesson == null) return NotFound("Dərs tapılmadı.");
        if (lesson.SubjectId == null) return BadRequest("Dərs hələ fənnə bağlı deyil.");

        var existing = await db.Exercises.Where(e => e.LessonId == id).ToListAsync();
        var existingIds = existing.Select(e => e.Id).ToHashSet();

        if (req.Exercises.Any(x => x.Id != null && !existingIds.Contains(x.Id.Value)))
            return BadRequest("Çalışmalardan biri bu dərsə aid deyil.");

        var keep = req.Exercises.Where(x => x.Id != null).Select(x => x.Id!.Value).ToHashSet();
        db.Exercises.RemoveRange(existing.Where(e => !keep.Contains(e.Id)));

        for (var i = 0; i < req.Exercises.Count; i++)
        {
            var x = req.Exercises[i];
            if (x.Id != null)
            {
                ApplyExercise(existing.First(e => e.Id == x.Id.Value), x, i, lesson.SubjectId.Value, id);
            }
            else
            {
                var e = new Exercise();
                ApplyExercise(e, x, i, lesson.SubjectId.Value, id);
                db.Exercises.Add(e);
            }
        }

        await db.SaveChangesAsync();
        return Ok(new { message = "Çalışmalar yadda saxlanıldı.", id });
    }

    private static string? ValidateLessonInfo(LessonInfoRequest req)
    {
        req.Title = req.Title?.Trim() ?? "";
        req.Topic = req.Topic?.Trim() ?? "";
        req.Description = req.Description?.Trim() ?? "";

        if (req.SubjectId == 0) return "Fənni seçin.";
        if (req.Title.Length == 0 || req.Title.Length > 200)
            return "Dərsin adı 1-200 simvol olmalıdır.";
        if (req.Topic.Length == 0 || req.Topic.Length > 200)
            return "Mövzunun adı 1-200 simvol olmalıdır.";
        if (req.Description.Length > 2000)
            return "Təsvir 2000 simvoldan uzun ola bilməz.";
        return null;
    }

    private static string? ValidateExerciseList(ExercisesRequest req)
    {
        req.Exercises ??= new();
        if (req.Exercises.Count > 100)
            return "Bir dərsə ən çox 100 çalışma əlavə etmək olar.";

        for (var i = 0; i < req.Exercises.Count; i++)
        {
            var x = req.Exercises[i];
            x.Title = x.Title?.Trim() ?? "";
            x.Content = x.Content?.Trim() ?? "";
            x.CorrectAnswer = x.CorrectAnswer?.Trim() ?? "";
            x.Solution = x.Solution?.Trim() ?? "";

            var n = i + 1;
            if (x.Content.Length == 0) return $"{n}-ci çalışmanın mətni boşdur.";
            if (x.Title.Length > 200) return $"{n}-ci çalışmanın başlığı çox uzundur.";
            if (x.Content.Length > 5000) return $"{n}-ci çalışmanın mətni çox uzundur.";
            if (x.CorrectAnswer.Length > 1000) return $"{n}-ci çalışmanın cavabı çox uzundur.";
            if (x.Solution.Length > 5000) return $"{n}-ci çalışmanın həlli çox uzundur.";
        }

        return null;
    }
    // === STUDİYA: KOLLOKVİUM (yalnız bu dərsin sualları) ===
    // Fənnin qrupları, sualsız (yeni dərs və ya fənni dəyişmiş dərs üçün)

    [HttpGet("studio/subjects/{subjectId:int}/theory-groups")]
    public async Task<IActionResult> GetSubjectTheoryGroups(int subjectId)
    {
        using var db = await _dbFactory.CreateDbContextAsync();
        if (!await db.Subjects.AnyAsync(s => s.Id == subjectId))
            return NotFound("Fənn tapılmadı.");

        var groups = await db.TheoryGroups
            .AsNoTracking()
            .Where(g => g.SubjectId == subjectId)
            .OrderBy(g => g.Id)
            .Select(g => new TheoryGroupInput { Id = g.Id, Title = g.Title })
            .ToListAsync();

        return Ok(new TheoryDeckData { SubjectId = subjectId, Groups = groups });
    }

    [HttpGet("studio/lessons/{id}/theory")]

    public async Task<IActionResult> GetStudioTheory(string id)
    {
        using var db = await _dbFactory.CreateDbContextAsync();
        var lesson = await db.Lessons.AsNoTracking().FirstOrDefaultAsync(l => l.Id == id);
        if (lesson == null) return NotFound("Dərs tapılmadı.");
        if (lesson.SubjectId == null) return Ok(new TheoryDeckData());

        var groups = await db.TheoryGroups
            .AsNoTracking()
            .Include(g => g.Items)
            .Where(g => g.SubjectId == lesson.SubjectId)
            .OrderBy(g => g.Id)
            .ToListAsync();

        return Ok(new TheoryDeckData
        {
            SubjectId = lesson.SubjectId.Value,
            Groups = groups.Select(g => new TheoryGroupInput
            {
                Id = g.Id,
                Title = g.Title,
                Items = g.Items
                    .Where(i => i.LessonId == id)
                    .OrderBy(i => i.Id)
                    .Select(i => new TheoryItemInput { Id = i.Id, Title = i.Title, LessonId = id })
                    .ToList()
            }).ToList()
        });
    }

    [HttpPut("studio/lessons/{id}/theory")]
    public async Task<IActionResult> SaveStudioTheory(string id, [FromBody] TheoryDeckRequest req)
    {
        req.Groups ??= new();
        foreach (var g in req.Groups)
        {
            g.Items ??= new();
            foreach (var it in g.Items) it.LessonId = id;
        }

        var error = ValidateTheory(req);
        if (error != null) return BadRequest(error);

        using var db = await _dbFactory.CreateDbContextAsync();

        var lesson = await db.Lessons.AsNoTracking().FirstOrDefaultAsync(l => l.Id == id);
        if (lesson == null) return NotFound("Dərs tapılmadı.");
        if (lesson.SubjectId == null) return BadRequest("Dərs hələ fənnə bağlı deyil.");

        var existing = await db.TheoryGroups
            .Include(g => g.Items)
            .Where(g => g.SubjectId == lesson.SubjectId)
            .ToListAsync();
        var groupById = existing.ToDictionary(g => g.Id);

        // Əvvəl hamısını yoxlayırıq
        for (var gi = 0; gi < req.Groups.Count; gi++)
        {
            var gx = req.Groups[gi];
            if (gx.Id == null) continue;

            if (!groupById.TryGetValue(gx.Id.Value, out var g))
                return BadRequest($"{gi + 1}-ci qrup bu fənnə aid deyil.");

            var ownIds = g.Items.Where(i => i.LessonId == id).Select(i => i.Id).ToHashSet();
            if (gx.Items.Any(x => x.Id != null && !ownIds.Contains(x.Id.Value)))
                return BadRequest($"{gi + 1}-ci qrupdakı suallardan biri bu dərsə aid deyil.");
        }

        foreach (var gx in req.Groups)
        {
            TheoryGroup g;
            if (gx.Id != null)
            {
                g = groupById[gx.Id.Value];
            }
            else
            {
                g = new TheoryGroup { SubjectId = lesson.SubjectId, Title = gx.Title };
                db.TheoryGroups.Add(g);
            }

            // Yalnız bu dərsin sualları dəyişir, qrupun adı və başqa dərslərin sualları qalır
            var keep = gx.Items.Where(x => x.Id != null).Select(x => x.Id!.Value).ToHashSet();
            db.TheoryItems.RemoveRange(
                g.Items.Where(i => i.LessonId == id && !keep.Contains(i.Id)).ToList());

            foreach (var x in gx.Items)
            {
                if (x.Id != null)
                    g.Items.First(i => i.Id == x.Id.Value).Title = x.Title;
                else
                    g.Items.Add(new TheoryItem { Title = x.Title, LessonId = id });
            }
        }

        await db.SaveChangesAsync();
        return Ok(new { message = "Kollokvium sualları yadda saxlanıldı.", id });
    }
    // === KOLLOKVİUM REDAKTORU ===

    [HttpGet("theory-editor/{subjectId:int}")]
    public async Task<IActionResult> GetTheoryEditor(int subjectId)
    {
        using var db = await _dbFactory.CreateDbContextAsync();
        var subject = await db.Subjects.AsNoTracking().FirstOrDefaultAsync(s => s.Id == subjectId);
        if (subject == null) return NotFound("Fənn tapılmadı.");

        var groups = await db.TheoryGroups
            .AsNoTracking()
            .Include(g => g.Items)
            .Where(g => g.SubjectId == subjectId)
            .OrderBy(g => g.Id)
            .ToListAsync();

        return Ok(new TheoryDeckData
        {
            SubjectId = subject.Id,
            SubjectName = subject.Name,
            Groups = groups.Select(g => new TheoryGroupInput
            {
                Id = g.Id,
                Title = g.Title,
                Items = g.Items.OrderBy(i => i.Id).Select(i => new TheoryItemInput
                {
                    Id = i.Id,
                    Title = i.Title,
                    LessonId = i.LessonId
                }).ToList()
            }).ToList()
        });
    }

    [HttpPut("theory-editor/{subjectId:int}")]
    public async Task<IActionResult> SaveTheoryEditor(int subjectId, [FromBody] TheoryDeckRequest req)
    {
        var error = ValidateTheory(req);
        if (error != null) return BadRequest(error);

        using var db = await _dbFactory.CreateDbContextAsync();

        if (!await db.Subjects.AnyAsync(s => s.Id == subjectId))
            return NotFound("Fənn tapılmadı.");

        var lessonIds = (await db.Lessons
            .Where(l => l.SubjectId == subjectId)
            .Select(l => l.Id)
            .ToListAsync()).ToHashSet();

        var existing = await db.TheoryGroups
            .Include(g => g.Items)
            .Where(g => g.SubjectId == subjectId)
            .ToListAsync();
        var groupById = existing.ToDictionary(g => g.Id);

        // Əvvəl hamısını yoxlayırıq, yalnız sonra dəyişiklik edirik
        for (var gi = 0; gi < req.Groups.Count; gi++)
        {
            var gx = req.Groups[gi];

            if (gx.Id != null && !groupById.ContainsKey(gx.Id.Value))
                return BadRequest($"{gi + 1}-ci qrup bu fənnə aid deyil.");

            var itemIds = gx.Id != null
                ? groupById[gx.Id.Value].Items.Select(i => i.Id).ToHashSet()
                : new HashSet<int>();

            for (var ii = 0; ii < gx.Items.Count; ii++)
            {
                var ix = gx.Items[ii];
                if (ix.Id != null && !itemIds.Contains(ix.Id.Value))
                    return BadRequest($"{gi + 1}-ci qrupun {ii + 1}-ci sualı bu qrupa aid deyil.");
                if (!lessonIds.Contains(ix.LessonId))
                    return BadRequest($"{gi + 1}-ci qrupun {ii + 1}-ci sualının dərsi bu fənnə aid deyil.");
            }
        }

        // Siyahıdan çıxarılan qruplar sualları ilə birlikdə silinir
        var keepGroups = req.Groups.Where(x => x.Id != null).Select(x => x.Id!.Value).ToHashSet();
        foreach (var g in existing.Where(g => !keepGroups.Contains(g.Id)))
        {
            db.TheoryItems.RemoveRange(g.Items);
            db.TheoryGroups.Remove(g);
        }

        foreach (var gx in req.Groups)
        {
            TheoryGroup g;
            if (gx.Id != null)
            {
                g = groupById[gx.Id.Value];
            }
            else
            {
                g = new TheoryGroup { SubjectId = subjectId };
                db.TheoryGroups.Add(g);
            }

            g.Title = gx.Title;

            var keepItems = gx.Items.Where(i => i.Id != null).Select(i => i.Id!.Value).ToHashSet();
            db.TheoryItems.RemoveRange(g.Items.Where(i => !keepItems.Contains(i.Id)).ToList());

            foreach (var ix in gx.Items)
            {
                if (ix.Id != null)
                {
                    var item = g.Items.First(i => i.Id == ix.Id.Value);
                    item.Title = ix.Title;
                    item.LessonId = ix.LessonId;
                }
                else
                {
                    g.Items.Add(new TheoryItem { Title = ix.Title, LessonId = ix.LessonId });
                }
            }
        }

        await db.SaveChangesAsync();
        return Ok(new { message = "Kollokvium sualları yadda saxlanıldı.", id = subjectId });
    }

    // Fənnə bağlı olmayan köhnə qruplar
    [HttpGet("theory-unlinked")]
    public async Task<IActionResult> GetUnlinkedTheory()
    {
        using var db = await _dbFactory.CreateDbContextAsync();
        var list = await db.TheoryGroups
            .AsNoTracking()
            .Where(g => g.SubjectId == null)
            .OrderBy(g => g.Id)
            .Select(g => new { g.Id, g.Title, ItemCount = g.Items.Count })
            .ToListAsync();
        return Ok(list);
    }

    [HttpPost("theory-groups/{id:int}/subject/{subjectId:int}")]
    public async Task<IActionResult> AttachTheoryGroup(int id, int subjectId)
    {
        using var db = await _dbFactory.CreateDbContextAsync();
        var group = await db.TheoryGroups.FindAsync(id);
        if (group == null) return NotFound("Qrup tapılmadı.");
        if (!await db.Subjects.AnyAsync(s => s.Id == subjectId))
            return BadRequest("Belə fənn mövcud deyil.");

        group.SubjectId = subjectId;
        await db.SaveChangesAsync();
        return Ok(new { message = "Qrup fənnə bağlandı." });
    }

    private static string? ValidateTheory(TheoryDeckRequest req)
    {
        req.Groups ??= new();
        if (req.Groups.Count > 20)
            return "Bir fənnə ən çox 20 qrup əlavə etmək olar.";

        for (var gi = 0; gi < req.Groups.Count; gi++)
        {
            var g = req.Groups[gi];
            g.Title = g.Title?.Trim() ?? "";
            g.Items ??= new();

            if (g.Title.Length == 0 || g.Title.Length > 200)
                return $"{gi + 1}-ci qrupun adı 1-200 simvol olmalıdır.";
            if (g.Items.Count > 200)
                return $"{gi + 1}-ci qrupda ən çox 200 sual ola bilər.";

            for (var ii = 0; ii < g.Items.Count; ii++)
            {
                var x = g.Items[ii];
                x.Title = x.Title?.Trim() ?? "";
                x.LessonId = x.LessonId?.Trim() ?? "";

                if (x.Title.Length == 0) return $"{gi + 1}-ci qrupun {ii + 1}-ci sualı boşdur.";
                if (x.Title.Length > 2000) return $"{gi + 1}-ci qrupun {ii + 1}-ci sualı çox uzundur.";
                if (x.LessonId.Length == 0) return $"{gi + 1}-ci qrupun {ii + 1}-ci sualı üçün dərs seçilməyib.";
            }
        }

        return null;
    }
    // === TEST REDAKTORU ===

    [HttpGet("quiz-editor/{lessonId}")]
    public async Task<IActionResult> GetQuizEditor(string lessonId)
    {
        using var db = await _dbFactory.CreateDbContextAsync();
        var lesson = await db.Lessons.AsNoTracking().FirstOrDefaultAsync(l => l.Id == lessonId);
        if (lesson == null) return NotFound("Dərs tapılmadı.");

        var quizzes = await db.QuizQuestions
            .AsNoTracking()
            .Where(q => q.LessonId == lessonId)
            .OrderBy(q => q.SortOrder)
            .Select(q => new QuizInput
            {
                Id = q.Id,
                Prompt = q.Prompt,
                Options = q.Options,
                Correct = q.Correct
            })
            .ToListAsync();

        return Ok(new QuizDeckData
        {
            LessonId = lesson.Id,
            LessonTitle = lesson.Title,
            SubjectId = lesson.SubjectId ?? 0,
            Quizzes = quizzes
        });
    }

    [HttpPut("quiz-editor/{lessonId}")]
    public async Task<IActionResult> SaveQuizEditor(string lessonId, [FromBody] QuizDeckRequest req)
    {
        var error = ValidateQuizzes(req);
        if (error != null) return BadRequest(error);

        using var db = await _dbFactory.CreateDbContextAsync();

        var lesson = await db.Lessons.AsNoTracking().FirstOrDefaultAsync(l => l.Id == lessonId);
        if (lesson == null) return NotFound("Dərs tapılmadı.");
        if (lesson.SubjectId == null)
            return BadRequest("Dərs hələ fənnə bağlı deyil.");

        var existing = await db.QuizQuestions.Where(q => q.LessonId == lessonId).ToListAsync();
        var existingIds = existing.Select(q => q.Id).ToHashSet();

        if (req.Quizzes.Any(x => !string.IsNullOrEmpty(x.Id) && !existingIds.Contains(x.Id)))
            return BadRequest("Testlərdən biri bu dərsə aid deyil.");

        var keep = req.Quizzes.Where(x => !string.IsNullOrEmpty(x.Id)).Select(x => x.Id!).ToHashSet();
        db.QuizQuestions.RemoveRange(existing.Where(q => !keep.Contains(q.Id)));

        var baseOrder = existing.Count > 0
            ? existing.Min(q => q.SortOrder)
            : (await db.QuizQuestions.MaxAsync(q => (int?)q.SortOrder) ?? -1) + 1;

        for (var i = 0; i < req.Quizzes.Count; i++)
        {
            var x = req.Quizzes[i];
            QuizQuestion q;

            if (!string.IsNullOrEmpty(x.Id))
            {
                q = existing.First(e => e.Id == x.Id);
            }
            else
            {
                q = new QuizQuestion { Id = "t-" + Guid.NewGuid().ToString("N")[..8] };
                db.QuizQuestions.Add(q);
            }

            q.LessonId = lessonId;
            q.SubjectId = lesson.SubjectId;
            q.Prompt = x.Prompt;
            q.Options = x.Options;
            q.Correct = x.Correct;
            q.SortOrder = baseOrder + i;
        }

        await db.SaveChangesAsync();
        return Ok(new { message = "Testlər yadda saxlanıldı.", id = lessonId });
    }

    private static string? ValidateQuizzes(QuizDeckRequest req)
    {
        req.Quizzes ??= new();
        if (req.Quizzes.Count > 200)
            return "Bir dərsə ən çox 200 test əlavə etmək olar.";

        for (var i = 0; i < req.Quizzes.Count; i++)
        {
            var x = req.Quizzes[i];
            var n = i + 1;

            x.Prompt = x.Prompt?.Trim() ?? "";
            x.Options = (x.Options ?? new()).Select(o => o?.Trim() ?? "").ToList();

            if (x.Prompt.Length == 0) return $"{n}-ci testin sualı boşdur.";
            if (x.Prompt.Length > 2000) return $"{n}-ci testin sualı çox uzundur.";
            if (x.Options.Count < 2 || x.Options.Count > 8)
                return $"{n}-ci testdə 2-8 variant olmalıdır.";
            if (x.Options.Any(o => o.Length == 0 || o.Length > 500))
                return $"{n}-ci testin variantları boş və ya çox uzundur.";
            if (x.Correct < 0 || x.Correct >= x.Options.Count)
                return $"{n}-ci testdə düzgün cavab seçilməyib.";
        }

        return null;
    }
    // === SLAYDLAR ===

    private const long MaxSlideImageBytes = 5 * 1024 * 1024;

    private static readonly Regex SlideImageUrl =
        new(@"^uploads/slides/[0-9a-f]{32}\.(png|jpg|webp)$", RegexOptions.Compiled);

    [HttpPost("slide-images")]
    [RequestSizeLimit(MaxSlideImageBytes + 1_048_576)]
    public async Task<IActionResult> UploadSlideImage([FromForm] IFormFile file)
    {
        if (file is null || file.Length == 0)
            return BadRequest("Fayl seçilməyib.");

        if (file.Length > MaxSlideImageBytes)
            return BadRequest("Şəkil 5 MB-dan böyük ola bilməz.");

        // Növ faylın real məzmununa görə təyin olunur
        var detected = await DetectTypeAsync(file);
        if (detected is null || detected.Value.Ext == "pdf")
            return BadRequest("Yalnız PNG, JPG və WebP şəkilləri qəbul olunur.");

        var dir = Path.Combine(_env.ContentRootPath, "Uploads", "slides");
        Directory.CreateDirectory(dir);

        var storedName = $"{Guid.NewGuid():N}.{detected.Value.Ext}";
        await using (var fs = System.IO.File.Create(Path.Combine(dir, storedName)))
        {
            await file.CopyToAsync(fs);
        }

        return Ok(new { url = $"uploads/slides/{storedName}" });
    }

    [HttpGet("slides/{lessonId}")]
    public async Task<IActionResult> GetSlides(string lessonId)
    {
        using var db = await _dbFactory.CreateDbContextAsync();
        var lesson = await db.Lessons.AsNoTracking().FirstOrDefaultAsync(l => l.Id == lessonId);
        if (lesson == null) return NotFound("Dərs tapılmadı.");

        var slides = await db.Slides
            .AsNoTracking()
            .Where(s => s.LessonId == lessonId)
            .OrderBy(s => s.SortOrder)
            .Select(s => new SlideInput
            {
                Id = s.Id,
                Title = s.Title,
                Content = s.Content,
                ImageUrl = s.ImageUrl
            })
            .ToListAsync();

        return Ok(new SlideDeckData
        {
            LessonId = lesson.Id,
            LessonTitle = lesson.Title,
            SubjectId = lesson.SubjectId ?? 0,
            Topic = lesson.Topic,
            Slides = slides
        });
    }

    [HttpPut("slides/{lessonId}")]
    public async Task<IActionResult> SaveSlides(string lessonId, [FromBody] SlideDeckRequest req)
    {
        var error = ValidateSlides(req);
        if (error != null) return BadRequest(error);

        using var db = await _dbFactory.CreateDbContextAsync();

        var lesson = await db.Lessons.FindAsync(lessonId);
        if (lesson == null) return NotFound("Dərs tapılmadı.");

        var existing = await db.Slides.Where(s => s.LessonId == lessonId).ToListAsync();
        var existingIds = existing.Select(s => s.Id).ToHashSet();

        if (req.Slides.Any(x => x.Id != null && !existingIds.Contains(x.Id.Value)))
            return BadRequest("Slaydlardan biri bu dərsə aid deyil.");

        lesson.Topic = req.Topic;

        // Siyahıdan çıxarılan slaydlar silinir
        var keepIds = req.Slides.Where(x => x.Id != null).Select(x => x.Id!.Value).ToHashSet();
        db.Slides.RemoveRange(existing.Where(s => !keepIds.Contains(s.Id)));

        for (var i = 0; i < req.Slides.Count; i++)
        {
            var x = req.Slides[i];
            var s = x.Id != null ? existing.First(e => e.Id == x.Id.Value) : new Slide();

            s.LessonId = lessonId;
            s.SortOrder = i;
            s.Title = x.Title;
            s.Content = x.Content;
            s.ImageUrl = string.IsNullOrEmpty(x.ImageUrl) ? null : x.ImageUrl;

            if (x.Id == null) db.Slides.Add(s);
        }

        // Artıq istifadə olunmayan şəkil faylları
        var keepImages = req.Slides
            .Select(x => x.ImageUrl)
            .Where(u => !string.IsNullOrEmpty(u))
            .ToHashSet();
        var orphans = existing
            .Select(s => s.ImageUrl)
            .Where(u => !string.IsNullOrEmpty(u) && !keepImages.Contains(u))
            .ToList();

        await db.SaveChangesAsync();

        foreach (var url in orphans)
        {
            var path = Path.Combine(_env.ContentRootPath, "Uploads", "slides", Path.GetFileName(url!));
            if (System.IO.File.Exists(path))
                System.IO.File.Delete(path);
        }

        return Ok(new { message = "Slaydlar yadda saxlanıldı.", id = lessonId });
    }

    private static string? ValidateSlides(SlideDeckRequest req)
    {
        req.Topic = req.Topic?.Trim() ?? "";
        req.Slides ??= new();

        if (req.Topic.Length == 0 || req.Topic.Length > 200)
            return "Mövzunun adı 1-200 simvol olmalıdır.";
        if (req.Slides.Count > 100)
            return "Bir dərsə ən çox 100 slayd əlavə etmək olar.";

        for (var i = 0; i < req.Slides.Count; i++)
        {
            var x = req.Slides[i];
            x.Title = x.Title?.Trim() ?? "";
            x.Content = x.Content?.Trim() ?? "";
            x.ImageUrl = string.IsNullOrWhiteSpace(x.ImageUrl) ? null : x.ImageUrl.Trim();

            var n = i + 1;
            if (x.Title.Length > 200) return $"{n}-ci slaydın başlığı çox uzundur.";
            if (x.Content.Length > 5000) return $"{n}-ci slaydın mətni çox uzundur.";
            if (x.Title.Length == 0 && x.Content.Length == 0 && x.ImageUrl == null)
                return $"{n}-ci slayd boşdur.";

            // Şəkil ünvanı yalnız bu panelin yüklədiyi formatda ola bilər
            if (x.ImageUrl != null && !SlideImageUrl.IsMatch(x.ImageUrl))
                return $"{n}-ci slaydın şəkil ünvanı yanlışdır.";
        }

        return null;
    }

    // === MATERİALLAR (PDF və şəkillər) ===
    // === MATERİALLAR (PDF) ===

    [HttpGet("materials")]
    public async Task<IActionResult> GetMaterials()
    {
        using var db = await _dbFactory.CreateDbContextAsync();
        var list = await db.Materials
            .AsNoTracking()
            .OrderByDescending(m => m.SortOrder)
            .Select(m => new MaterialListItem
            {
                Id = m.Id,
                Title = m.Title,
                Type = m.Type,
                Url = m.Url,
                Description = m.Description,
                SubjectId = m.SubjectId,
                SubjectName = m.Subject != null ? m.Subject.Name : null,
                LessonId = m.LessonId,
                LessonTitle = m.Lesson != null ? m.Lesson.Title : null
            })
            .ToListAsync();

        return Ok(list);
    }

    [HttpPost("materials")]
    [RequestSizeLimit(MaxUploadBytes + 1_048_576)]
    public async Task<IActionResult> UploadMaterial(
        [FromForm] IFormFile file,
        [FromForm] string title,
        [FromForm] int subjectId,
        [FromForm] string? lessonId,
        [FromForm] string? description)
    {
        if (file is null || file.Length == 0)
            return BadRequest("Fayl seçilməyib.");

        if (file.Length > MaxUploadBytes)
            return BadRequest("Fayl 15 MB-dan böyük ola bilməz.");

        title = title?.Trim() ?? "";
        if (title.Length == 0 || title.Length > 200)
            return BadRequest("Mövzunun adı 1-200 simvol olmalıdır.");

        lessonId = string.IsNullOrWhiteSpace(lessonId) ? null : lessonId.Trim();

        using var db = await _dbFactory.CreateDbContextAsync();

        // Əvvəl bazanı yoxlayırıq, fayl yalnız hər şey düzgün olanda diskə yazılır
        if (!await db.Subjects.AnyAsync(s => s.Id == subjectId))
            return BadRequest("Belə fənn mövcud deyil.");

        if (lessonId != null)
        {
            var lesson = await db.Lessons
                .AsNoTracking()
                .Where(l => l.Id == lessonId)
                .Select(l => new { l.SubjectId })
                .FirstOrDefaultAsync();

            if (lesson is null)
                return BadRequest("Belə dərs mövcud deyil.");

            if (lesson.SubjectId != null && lesson.SubjectId != subjectId)
                return BadRequest("Seçilən dərs bu fənnə aid deyil.");
        }

        // Növ faylın real məzmununa görə təyin olunur (ad və ya Content-Type-a güvənmirik)
        var detected = await DetectTypeAsync(file);
        if (detected is null || detected.Value.Ext != "pdf")
            return BadRequest("Yalnız PDF faylı qəbul olunur.");

        var uploadsDir = Path.Combine(_env.ContentRootPath, "Uploads");
        Directory.CreateDirectory(uploadsDir);

        var storedName = $"{Guid.NewGuid():N}.pdf";
        var fullPath = Path.Combine(uploadsDir, storedName);

        await using (var fs = System.IO.File.Create(fullPath))
        {
            await file.CopyToAsync(fs);
        }

        try
        {
            var material = new Material
            {
                Id = "m-" + Guid.NewGuid().ToString("N")[..8],
                Title = title,
                Description = description?.Trim() ?? "",
                Type = "PDF",
                Url = $"uploads/{storedName}",
                SubjectId = subjectId,
                LessonId = lessonId,
                SortOrder = (await db.Materials.MaxAsync(m => (int?)m.SortOrder) ?? -1) + 1
            };

            db.Materials.Add(material);
            await db.SaveChangesAsync();

            return Ok(new { message = "PDF əlavə edildi.", id = material.Id, url = material.Url });
        }
        catch
        {
            // Bazaya yazıla bilmədisə, yetim fayl qalmasın
            if (System.IO.File.Exists(fullPath))
                System.IO.File.Delete(fullPath);
            throw;
        }
    }

    [HttpDelete("materials/{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteMaterial(string id)
    {
        using var db = await _dbFactory.CreateDbContextAsync();
        var material = await db.Materials.FindAsync(id);
        if (material == null) return NotFound("Material tapılmadı.");

        db.Materials.Remove(material);
        await db.SaveChangesAsync();

        // Faylı yalnız bu panelin yüklədiyi qovluqdan silirik
        if (material.Url.StartsWith("uploads/", StringComparison.Ordinal))
        {
            var name = Path.GetFileName(material.Url);
            var path = Path.Combine(_env.ContentRootPath, "Uploads", name);
            if (System.IO.File.Exists(path))
                System.IO.File.Delete(path);
        }

        return Ok(new { message = "Material silindi." });
    }

    // Faylın ilk baytlarına görə növünü təyin edir
    private static async Task<(string Ext, string Type)?> DetectTypeAsync(IFormFile file)
    {
        var head = new byte[12];

        await using var stream = file.OpenReadStream();
        var read = await stream.ReadAtLeastAsync(head, head.Length, throwOnEndOfStream: false);
        if (read < 8) return null;

        // PDF: %PDF-
        if (head[0] == 0x25 && head[1] == 0x50 && head[2] == 0x44 && head[3] == 0x46 && head[4] == 0x2D)
            return ("pdf", "PDF");

        // PNG
        if (head[0] == 0x89 && head[1] == 0x50 && head[2] == 0x4E && head[3] == 0x47 &&
            head[4] == 0x0D && head[5] == 0x0A && head[6] == 0x1A && head[7] == 0x0A)
            return ("png", "Şəkil");

        // JPEG
        if (head[0] == 0xFF && head[1] == 0xD8 && head[2] == 0xFF)
            return ("jpg", "Şəkil");

        // WebP
        if (read >= 12 &&
            head[0] == 0x52 && head[1] == 0x49 && head[2] == 0x46 && head[3] == 0x46 &&
            head[8] == 0x57 && head[9] == 0x45 && head[10] == 0x42 && head[11] == 0x50)
            return ("webp", "Şəkil");

        return null;
    }
}
