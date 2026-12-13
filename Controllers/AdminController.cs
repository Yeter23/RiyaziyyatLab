using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RiyaziyyatLab.Data;
using RiyaziyyatLab.Models;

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

    // === DƏRSLƏR ===

    [HttpPost("lessons")]
    public async Task<IActionResult> AddLesson([FromBody] Lesson lesson)
    {
        lesson.Id = lesson.Id?.Trim() ?? "";
        if (lesson.Id.Length == 0 || string.IsNullOrWhiteSpace(lesson.Title))
            return BadRequest("ID və başlıq boş ola bilməz.");

        using var db = await _dbFactory.CreateDbContextAsync();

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

        await db.SaveChangesAsync();
        return Ok(new { message = "Dərs yeniləndi." });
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

    // === MATERİALLAR (PDF və şəkillər) ===

    [HttpGet("materials")]
    public async Task<IActionResult> GetMaterials()
    {
        using var db = await _dbFactory.CreateDbContextAsync();
        var list = await db.Materials.AsNoTracking().OrderBy(m => m.SortOrder).ToListAsync();
        return Ok(list);
    }

    [HttpPost("materials")]
    [RequestSizeLimit(MaxUploadBytes + 1_048_576)]
    public async Task<IActionResult> UploadMaterial(
        [FromForm] IFormFile file,
        [FromForm] string title,
        [FromForm] string? description)
    {
        if (file is null || file.Length == 0)
            return BadRequest("Fayl seçilməyib.");

        if (file.Length > MaxUploadBytes)
            return BadRequest("Fayl 15 MB-dan böyük ola bilməz.");

        title = title?.Trim() ?? "";
        if (title.Length == 0 || title.Length > 200)
            return BadRequest("Başlıq 1-200 simvol olmalıdır.");

        // Faylın növü adına və ya göndərilən tipə görə yox, real məzmununa görə təyin olunur
        var detected = await DetectTypeAsync(file);
        if (detected is null)
            return BadRequest("Yalnız PDF, PNG, JPG və WebP faylları qəbul olunur.");

        var uploadsDir = Path.Combine(_env.ContentRootPath, "Uploads");
        Directory.CreateDirectory(uploadsDir);

        var storedName = $"{Guid.NewGuid():N}.{detected.Value.Ext}";
        var fullPath = Path.Combine(uploadsDir, storedName);

        await using (var fs = System.IO.File.Create(fullPath))
        {
            await file.CopyToAsync(fs);
        }

        try
        {
            using var db = await _dbFactory.CreateDbContextAsync();

            var material = new Material
            {
                Id = "m-" + Guid.NewGuid().ToString("N")[..8],
                Title = title,
                Description = description?.Trim() ?? "",
                Type = detected.Value.Type,
                Url = $"uploads/{storedName}",
                SortOrder = (await db.Materials.MaxAsync(m => (int?)m.SortOrder) ?? -1) + 1
            };

            db.Materials.Add(material);
            await db.SaveChangesAsync();

            return Ok(new { message = "Material əlavə edildi.", id = material.Id, url = material.Url });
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

        // Faylı yalnız bu panelin yüklədiyi qovluqdan silirik (köhnə materials/ qovluğuna toxunmuruq)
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

        // WebP: "RIFF" .... "WEBP"
        if (read >= 12 &&
            head[0] == 0x52 && head[1] == 0x49 && head[2] == 0x46 && head[3] == 0x46 &&
            head[8] == 0x57 && head[9] == 0x45 && head[10] == 0x42 && head[11] == 0x50)
            return ("webp", "Şəkil");

        return null;
    }
}