using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using RiyaziyyatLab.Data;
using RiyaziyyatLab.Models;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace RiyaziyyatLab.Services;

public class AuthService
{
    // İstifadəçi tapılmayanda da BCrypt işləsin ki, cavab vaxtı eyni olsun
    private static readonly string DummyHash =
        BCrypt.Net.BCrypt.HashPassword("vaxt-yoxlamasi-ucun-saxta-parol");

    private readonly IDbContextFactory<AppDbContext> _dbFactory;
    private readonly IConfiguration _config;

    public AuthService(IDbContextFactory<AppDbContext> dbFactory, IConfiguration config)
    {
        _dbFactory = dbFactory;
        _config = config;
    }

    public async Task<User?> RegisterAsync(string username, string password, string role = "Student")
    {
        username = username.Trim();
        var lower = username.ToLowerInvariant();

        using var db = await _dbFactory.CreateDbContextAsync();

        // "Admin" və "admin" kimi oxşar adların qarşısını alır
        if (await db.Users.AnyAsync(u => u.Username.ToLower() == lower))
            return null;

        var user = new User
        {
            Username = username,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
            Role = role
        };

        db.Users.Add(user);

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Eyni anda eyni ad yaradılıbsa (unikal indeks tutur)
            return null;
        }

        return user;
    }

    public async Task<string?> LoginAsync(string username, string password)
    {
        username = username.Trim();

        using var db = await _dbFactory.CreateDbContextAsync();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Username == username);

        // İstifadəçi olsa da, olmasa da BCrypt bir dəfə işləyir
        var hash = user?.PasswordHash ?? DummyHash;
        var passwordOk = BCrypt.Net.BCrypt.Verify(password, hash);

        if (user == null || !passwordOk)
            return null;

        return GenerateJwtToken(user);
    }

    private string GenerateJwtToken(User user)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.Username),
            new Claim(ClaimTypes.Role, user.Role)
        };

        // Müəllim və Admin tokenləri qısa ömürlüdür, tələbə tokeni daha uzun
        var lifetime = user.Role == "Student"
            ? TimeSpan.FromHours(12)
            : TimeSpan.FromHours(2);

        var now = DateTime.UtcNow;

        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"],
            audience: _config["Jwt:Audience"],
            claims: claims,
            notBefore: now,
            expires: now.Add(lifetime),
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}