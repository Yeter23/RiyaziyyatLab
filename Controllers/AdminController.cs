using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RiyaziyyatLab.Data;
using RiyaziyyatLab.Models;

namespace RiyaziyyatLab.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")] // Yalnız Admin rolu olanlar daxil ola bilər
public class AdminController : ControllerBase
{
    private readonly IDbContextFactory<AppDbContext> _dbFactory;

    public AdminController(IDbContextFactory<AppDbContext> dbFactory)
    {
        _dbFactory = dbFactory;
    }

    // === DƏRSLƏR (LESSONS) ===

    [HttpPost("lessons")]
    public async Task<IActionResult> AddLesson([FromBody] Lesson lesson)
    {
        using var db = await _dbFactory.CreateDbContextAsync();
        db.Lessons.Add(lesson);
        await db.SaveChangesAsync();
        return Ok(new { message = "Dərs əlavə edildi.", id = lesson.Id });
    }

    [HttpPut("lessons/{id}")]
    public async Task<IActionResult> UpdateLesson(string id, [FromBody] Lesson updatedLesson)
    {
        using var db = await _dbFactory.CreateDbContextAsync();
        var lesson = await db.Lessons.FindAsync(id);
        if (lesson == null) return NotFound("Dərs tapılmadı.");

        lesson.Title = updatedLesson.Title;
        lesson.Description = updatedLesson.Description;
        lesson.Formula = updatedLesson.Formula;
        lesson.Category = updatedLesson.Category;
        // Digər xassələri də yeniləyə bilərsiniz

        await db.SaveChangesAsync();
        return Ok(new { message = "Dərs yeniləndi." });
    }

    [HttpDelete("lessons/{id}")]
    public async Task<IActionResult> DeleteLesson(string id)
    {
        using var db = await _dbFactory.CreateDbContextAsync();
        var lesson = await db.Lessons.FindAsync(id);
        if (lesson == null) return NotFound("Dərs tapılmadı.");

        db.Lessons.Remove(lesson);
        await db.SaveChangesAsync();
        return Ok(new { message = "Dərs silindi." });
    }

    // === SUALLAR (QUESTIONS) ===

    [HttpPost("questions")]
    public async Task<IActionResult> AddQuestion([FromBody] Question question)
    {
        using var db = await _dbFactory.CreateDbContextAsync();
        db.Questions.Add(question);
        await db.SaveChangesAsync();
        return Ok(new { message = "Sual əlavə edildi.", id = question.Id });
    }

    [HttpPut("questions/{id}")]
    public async Task<IActionResult> UpdateQuestion(string id, [FromBody] Question updatedQuestion)
    {
        using var db = await _dbFactory.CreateDbContextAsync();
        var question = await db.Questions.FindAsync(id);
        if (question == null) return NotFound("Sual tapılmadı.");

        question.Prompt = updatedQuestion.Prompt;
        question.Answer = updatedQuestion.Answer;
        question.Category = updatedQuestion.Category;
        question.LessonId = updatedQuestion.LessonId;

        await db.SaveChangesAsync();
        return Ok(new { message = "Sual yeniləndi." });
    }

    [HttpDelete("questions/{id}")]
    public async Task<IActionResult> DeleteQuestion(string id)
    {
        using var db = await _dbFactory.CreateDbContextAsync();
        var question = await db.Questions.FindAsync(id);
        if (question == null) return NotFound("Sual tapılmadı.");

        db.Questions.Remove(question);
        await db.SaveChangesAsync();
        return Ok(new { message = "Sual silindi." });
    }

    // === TESTLƏR (QUIZ) ===

    [HttpPost("quizzes")]
    public async Task<IActionResult> AddQuiz([FromBody] QuizQuestion quiz)
    {
        using var db = await _dbFactory.CreateDbContextAsync();
        db.QuizQuestions.Add(quiz);
        await db.SaveChangesAsync();
        return Ok(new { message = "Test əlavə edildi.", id = quiz.Id });
    }

    [HttpDelete("quizzes/{id}")]
    public async Task<IActionResult> DeleteQuiz(string id)
    {
        using var db = await _dbFactory.CreateDbContextAsync();
        var quiz = await db.QuizQuestions.FindAsync(id);
        if (quiz == null) return NotFound("Test tapılmadı.");

        db.QuizQuestions.Remove(quiz);
        await db.SaveChangesAsync();
        return Ok(new { message = "Test silindi." });
    }
}