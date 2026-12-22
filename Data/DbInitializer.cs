using System.Text.Json;
using RiyaziyyatLab.Models;

namespace RiyaziyyatLab.Data;

public static class DbInitializer
{
    public static void Seed(AppDbContext db, string contentRootPath, IConfiguration config)
    {
        SeedContent(db, contentRootPath);
        SeedSubjects(db);
        AssignSubjectsToLessons(db);
        EnsureAdmin(db, config);
    }

    private static void SeedContent(AppDbContext db, string contentRootPath)
    {
        if (db.Lessons.Any())
            return;

        var path = Path.Combine(contentRootPath, "Data", "riyaziyyat-content.json");
        var json = File.ReadAllText(path);

        var content = JsonSerializer.Deserialize<ContentRoot>(json,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        if (content is null)
            return;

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

    private static void SeedSubjects(AppDbContext db)
    {
        if (db.Subjects.Any()) return;

        var subjects = new List<Subject>
        {
            new Subject { Name = "Diferensial tənliklər", Description = "Adi və xüsusi törəməli diferensial tənliklər, xətti sistemlər", Icon = "dy/dx", Category = "Bakalavr", LessonCount = 11, MaterialCount = 24 },
            new Subject { Name = "Xətti cəbr və həndəsə", Description = "Matrislər, vektor fəzaları, xətti operatorlar, analitik həndəsə", Icon = "[a 0; 1 0]", Category = "Bakalavr", LessonCount = 14, MaterialCount = 32 },
            new Subject { Name = "Riyazi analiz", Description = "Funksiyalar, limitlər, törəmə, inteqral, ardıcıllıqlar və sıralar", Icon = "∫ dx", Category = "Bakalavr", LessonCount = 22, MaterialCount = 48 },
            new Subject { Name = "Diskret riyaziyyat", Description = "Çoxluqlar, qraflar nəzəriyyəsi, kombinatorika, məntiq", Icon = "⋈", Category = "Əsas fənn", LessonCount = 10, MaterialCount = 18 },
            new Subject { Name = "Ehtimal nəzəriyyəsi və riyazi statistika", Description = "Təsadüfi hadisələr, paylanmalar, hipotezlərin yoxlanılması", Icon = "📊", Category = "Əsas fənn", LessonCount = 12, MaterialCount = 20 },
            new Subject { Name = "Kompleks dəyişənli funksiyalar nəzəriyyəsi", Description = "Kompleks müstəvi, analitik funksiyalar, kontur inteqralları", Icon = "f(z)", Category = "İxtisas fənni", LessonCount = 8, MaterialCount = 15 },
            new Subject { Name = "Hesablama riyaziyyatı", Description = "Ədədi üsullar, approksimasiya, interpolyasiya", Icon = "∑", Category = "İxtisas fənni", LessonCount = 9, MaterialCount = 16 },
            new Subject { Name = "Abstrakt cəbr və topologiya", Description = "Qruplar, halqalar, sahələr, metrik fəzalar", Icon = "𝔾", Category = "İxtisas fənni", LessonCount = 12, MaterialCount = 22 }
        };

        db.Subjects.AddRange(subjects);
        db.SaveChanges();
    }

    private static void AssignSubjectsToLessons(AppDbContext db)
    {
        if (db.Lessons.Any(l => l.SubjectId != null)) return;

        var subjects = db.Subjects.ToList();
        var lessons = db.Lessons.ToList();

        foreach (var lesson in lessons)
        {
            var subject = subjects.FirstOrDefault(s =>
                s.Name.Contains(lesson.Category) ||
                lesson.Category.Contains(s.Name) ||
                s.Name == lesson.Category);

            if (subject != null)
            {
                lesson.SubjectId = subject.Id;
            }
        }

        db.SaveChanges();
    }

    private static void EnsureAdmin(AppDbContext db, IConfiguration config)
    {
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