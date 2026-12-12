using System.Text.Json;
using RiyaziyyatLab.Models;

namespace RiyaziyyatLab.Data;

public static class DbInitializer
{
    public static void Seed(AppDbContext db, string contentRootPath)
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

        // İlk Admin istifadəçisini yarat (əgər yoxdursa)
        if (!db.Users.Any(u => u.Username == "admin"))
        {
            var admin = new User
            {
                Username = "admin",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("admin123"),
                Role = "Admin"
            };
            db.Users.Add(admin);
            db.SaveChanges();
        }

        System.Diagnostics.Debug.WriteLine(
            $"Seed: {db.Lessons.Count()} dərs, {db.Questions.Count()} məşq, " +
            $"{db.QuizQuestions.Count()} test, {db.Materials.Count()} material");
    }
}