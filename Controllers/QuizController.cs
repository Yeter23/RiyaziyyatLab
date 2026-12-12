using Microsoft.AspNetCore.Mvc;
using RiyaziyyatLab.Models;
using RiyaziyyatLab.Services;

namespace RiyaziyyatLab.Controllers;

[ApiController]
[Route("api/[controller]")]
public class QuizController : ControllerBase
{
    private readonly ContentService _contentService;

    public QuizController(ContentService contentService)
    {
        _contentService = contentService;
    }

    // GET: api/quiz
    [HttpGet]
    public async Task<ActionResult<IEnumerable<QuizQuestion>>> GetAll()
    {
        var quizzes = await _contentService.GetQuizAsync();
        return Ok(quizzes);
    }

    // GET: api/quiz/lesson/b1
    [HttpGet("lesson/{lessonId}")]
    public ActionResult<IEnumerable<QuizQuestion>> GetByLesson(string lessonId)
    {
        var quizzes = _contentService.GetQuizForLesson(lessonId);
        return Ok(quizzes);
    }
}