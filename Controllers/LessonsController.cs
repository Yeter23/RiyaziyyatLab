using Microsoft.AspNetCore.Mvc;
using RiyaziyyatLab.Models;
using RiyaziyyatLab.Services;

namespace RiyaziyyatLab.Controllers;

[ApiController]
[Route("api/[controller]")]
public class LessonsController : ControllerBase
{
    private readonly ContentService _contentService;

    public LessonsController(ContentService contentService)
    {
        _contentService = contentService;
    }

    // GET: api/lessons
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Lesson>>> GetAll()
    {
        var lessons = await _contentService.GetLessonsAsync();
        return Ok(lessons);
    }

    // GET: api/lessons/b1
    [HttpGet("{id}")]
    public async Task<ActionResult<Lesson>> GetById(string id)
    {
        var lesson = await _contentService.GetLessonByIdAsync(id);
        if (lesson == null) return NotFound();
        return Ok(lesson);
    }

    // GET: api/lessons/categories
    [HttpGet("categories")]
    public async Task<ActionResult<IEnumerable<string>>> GetCategories()
    {
        var lessons = await _contentService.GetLessonsAsync();
        var categories = lessons.Select(l => l.Category).Distinct().ToList();
        return Ok(categories);
    }
}