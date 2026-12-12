using Microsoft.AspNetCore.Mvc;
using RiyaziyyatLab.Models;
using RiyaziyyatLab.Services;

namespace RiyaziyyatLab.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProgressController : ControllerBase
{
    private readonly ProgressService _progressService;

    public ProgressController(ProgressService progressService)
    {
        _progressService = progressService;
    }

    // GET: api/progress/summary
    [HttpGet("summary")]
    public async Task<ActionResult<RiyaziyyatLab.Services.ProgressSummary>> GetSummary()
    {
        var summary = await _progressService.GetSummaryAsync();
        return Ok(summary);
    }

    // POST: api/progress/attempt
    [HttpPost("attempt")]
    public async Task<IActionResult> RecordAttempt([FromBody] AttemptDto dto)
    {
        if (dto == null) return BadRequest();

        await _progressService.RecordAttemptAsync(dto.QuestionId, dto.UserAnswer, dto.IsCorrect, dto.LessonId);
        return Ok(new { message = "Cavab yadda saxlanıldı." });
    }

    // POST: api/progress/complete-lesson/b1
    [HttpPost("complete-lesson/{lessonId}")]
    public async Task<IActionResult> CompleteLesson(string lessonId)
    {
        await _progressService.MarkLessonCompletedAsync(lessonId);
        return Ok(new { message = "Dərs bitmiş kimi qeyd edildi." });
    }
    // GET: api/progress/stats/categories
    [HttpGet("stats/categories")]
    public async Task<ActionResult<Dictionary<string, int>>> GetCategoryStats()
    {
        var stats = await _progressService.GetCorrectAnswersByCategoryAsync();
        return Ok(stats);
    }

    // GET: api/progress/stats/most-wrong
    [HttpGet("stats/most-wrong")]
    public async Task<ActionResult<List<string>>> GetMostWrongQuestions()
    {
        var questions = await _progressService.GetMostWrongQuestionsAsync();
        return Ok(questions);
    }

    // GET: api/progress/stats/accuracy
    [HttpGet("stats/accuracy")]
    public async Task<ActionResult<double>> GetOverallAccuracy()
    {
        var accuracy = await _progressService.GetOverallAccuracyAsync();
        return Ok(new { accuracy = $"{accuracy:F2}%" });
    }
}

// Gələn məlumat üçün kiçik bir DTO (Data Transfer Object)
public class AttemptDto
{
    public string QuestionId { get; set; } = string.Empty;
    public string UserAnswer { get; set; } = string.Empty;
    public bool IsCorrect { get; set; }
    public string LessonId { get; set; } = string.Empty;
}