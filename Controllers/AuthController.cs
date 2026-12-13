using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using RiyaziyyatLab.Services;

namespace RiyaziyyatLab.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private static readonly string[] AllowedRoles = { "Student", "Teacher", "Admin" };

    private readonly AuthService _authService;

    public AuthController(AuthService authService)
    {
        _authService = authService;
    }

    // Açıq qeydiyyat: rol HƏMİŞƏ "Student"-dir. Müştərinin göndərdiyi rola baxılmır.
    [HttpPost("register")]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> Register([FromBody] AuthDto dto)
    {
        var error = Validate(dto);
        if (error != null) return BadRequest(error);

        var user = await _authService.RegisterAsync(dto.Username.Trim(), dto.Password, "Student");
        if (user == null) return BadRequest("Bu istifadəçi adı artıq mövcuddur.");

        return Ok(new { message = "Qeydiyyat uğurludur." });
    }

    // Müəllim və Admin hesabını yalnız Admin yarada bilər
    [HttpPost("create-user")]
    [Authorize(Roles = "Admin")]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> CreateUser([FromBody] CreateUserDto dto)
    {
        var error = Validate(dto);
        if (error != null) return BadRequest(error);

        if (!AllowedRoles.Contains(dto.Role))
            return BadRequest("Rol yalnız Student, Teacher və ya Admin ola bilər.");

        var user = await _authService.RegisterAsync(dto.Username.Trim(), dto.Password, dto.Role);
        if (user == null) return BadRequest("Bu istifadəçi adı artıq mövcuddur.");

        return Ok(new { message = $"{dto.Role} hesabı yaradıldı." });
    }

    [HttpPost("login")]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> Login([FromBody] AuthDto dto)
    {
        var token = await _authService.LoginAsync(dto.Username?.Trim() ?? "", dto.Password ?? "");
        if (token == null) return Unauthorized("İstifadəçi adı və ya şifrə yanlışdır.");

        return Ok(new { token });
    }

    private static string? Validate(AuthDto dto)
    {
        var name = dto.Username?.Trim() ?? "";

        if (name.Length < 3 || name.Length > 50)
            return "İstifadəçi adı 3-50 simvol olmalıdır.";

        if ((dto.Password?.Length ?? 0) < 6 || (dto.Password?.Length ?? 0) > 72)
            return "Şifrə 6-72 simvol olmalıdır.";

        return null;
    }
}

public class AuthDto
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class CreateUserDto : AuthDto
{
    public string Role { get; set; } = "Teacher";
}