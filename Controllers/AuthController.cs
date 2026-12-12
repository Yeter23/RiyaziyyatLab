using Microsoft.AspNetCore.Mvc;
using RiyaziyyatLab.Services;

namespace RiyaziyyatLab.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly AuthService _authService;

    public AuthController(AuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] AuthDto dto)
    {
        var user = await _authService.RegisterAsync(dto.Username, dto.Password);
        if (user == null) return BadRequest("Bu istifadəçi adı artıq mövcuddur.");
        return Ok(new { message = "Qeydiyyat uğurludur." });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] AuthDto dto)
    {
        var token = await _authService.LoginAsync(dto.Username, dto.Password);
        if (token == null) return Unauthorized("İstifadəçi adı və ya şifrə yanlışdır.");
        return Ok(new { token });
    }
}

public class AuthDto
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}