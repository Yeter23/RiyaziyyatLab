using Microsoft.AspNetCore.Mvc;
using RiyaziyyatLab.Models;
using RiyaziyyatLab.Services;

namespace RiyaziyyatLab.Controllers;

[ApiController]
[Route("api/[controller]")]
public class QuestionsController : ControllerBase
{
    private readonly ContentService _contentService;

    public QuestionsController(ContentService contentService)
    {
        _contentService = contentService;
    }

    // GET: api/questions
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Question>>> GetAll()
    {
        var questions = await _contentService.GetQuestionsAsync();
        return Ok(questions);
    }

    // GET: api/questions/lesson/b1
    [HttpGet("lesson/{lessonId}")]
    public ActionResult<IEnumerable<Question>> GetByLesson(string lessonId)
    {
        var questions = _contentService.GetQuestionsForLesson(lessonId);
        return Ok(questions);
    }
}