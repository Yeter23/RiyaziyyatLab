using System.Text.Json;
using RiyaziyyatLab.Models;

namespace RiyaziyyatLab.Data;

public static class DbInitializer
{
    public static void Seed(AppDbContext db, string contentRootPath, IConfiguration config)
    {
        SeedContent(db, contentRootPath);
        EnsureAdmin(db, config);
    }

    private static void SeedContent(AppDbContext db, string contentRootPath)
    {
        // Baza artıq doludursa, təkrar doldurma
        if (db.Lessons.Any())
            return;

        var path = Path.Combine(contentRootPath, "Data", "riyaziyyat-content.json");
        var json = File.ReadAllText(path);

        var content = JsonSerializer.Deserialize<ContentRoot>(json,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        if (content is null)
            return;

        // JSON-dakı sıranı yadda saxla
        for (int i = 0; i < content.Lessons.Count; i++) content.Lessons[i].SortOrder = i;
        for (int i = 0; i < content.Questions.Count; i++) content.Questions[i].SortOrder = i;
        for (int i = 0; i < content.Quiz.Count; i++) content.Quiz[i].SortOrder = i;
        for (int i = 0; i < content.Materials.Count; i++) content.Materials[i].SortOrder = i;

        db.Lessons.AddRange(content.Lessons);
        db.Questions.AddRange(content.Questions);
        db.QuizQuestions.AddRange(content.Quiz);
        db.Materials.AddRange(content.Materials);
        db.TheoryGroups.AddRange(content.Theory);

        db.SaveChanges();

        System.Diagnostics.Debug.WriteLine(
            $"Seed: {db.Lessons.Count()} dərs, {db.Questions.Count()} məşq, " +
            $"{db.QuizQuestions.Count()} test, {db.Materials.Count()} material");
    }

    // İlk Admin yalnız konfiqurasiyadan gələn məlumatlarla yaradılır.
    // Parol kodda YAZILMIR.
    private static void EnsureAdmin(AppDbContext db, IConfiguration config)
    {
        // Admin artıq varsa, toxunma
        if (db.Users.Any(u => u.Role == "Admin"))
            return;

        var username = config["Admin:Username"];
        var password = config["Admin:Password"];

        if (string.IsNullOrWhiteSpace(username) ||
            string.IsNullOrWhiteSpace(password) ||
            password.Length < 12 || password.Length > 72)
        {
            Console.WriteLine(
                "XƏBƏRDARLIQ: Admin hesabı yaradılmadı. Admin:Username və Admin:Password " +
                "(12-72 simvol) təyin edin.");
            return;
        }

        db.Users.Add(new User
        {
            Username = username.Trim(),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
            Role = "Admin"
        });

        db.SaveChanges();
    }
}