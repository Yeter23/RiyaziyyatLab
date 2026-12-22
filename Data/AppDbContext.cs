using Microsoft.EntityFrameworkCore;
using RiyaziyyatLab.Models;


namespace RiyaziyyatLab.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Lesson> Lessons => Set<Lesson>();
    public DbSet<Question> Questions => Set<Question>();
    public DbSet<QuizQuestion> QuizQuestions => Set<QuizQuestion>();
    public DbSet<Material> Materials => Set<Material>();
    public DbSet<TheoryGroup> TheoryGroups => Set<TheoryGroup>();
    public DbSet<TheoryItem> TheoryItems => Set<TheoryItem>();
    public DbSet<CompletedLesson> CompletedLessons => Set<CompletedLesson>();
    public DbSet<Attempt> Attempts => Set<Attempt>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Subject> Subjects => Set<Subject>();
    public DbSet<Exercise> Exercises => Set<Exercise>();
    public DbSet<Slide> Slides => Set<Slide>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Hər məşq, test və nəzəriyyə bəndi bir dərsə bağlıdır
        modelBuilder.Entity<Question>()
            .HasOne<Lesson>().WithMany()
            .HasForeignKey(q => q.LessonId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<QuizQuestion>()
            .HasOne<Lesson>().WithMany()
            .HasForeignKey(q => q.LessonId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<TheoryItem>()
            .HasOne<Lesson>().WithMany()
            .HasForeignKey(t => t.LessonId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Attempt>()
       .HasOne(a => a.Question)
       .WithMany()
       .HasForeignKey(a => a.QuestionId)
       .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<User>()
    .HasIndex(u => u.Username)
    .IsUnique();
        modelBuilder.Entity<Lesson>()
    .HasOne(l => l.Subject)
    .WithMany(s => s.Lessons)
    .HasForeignKey(l => l.SubjectId)
    .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Exercise>()
            .HasOne(e => e.Subject)
            .WithMany(s => s.Exercises)
            .HasForeignKey(e => e.SubjectId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<QuizQuestion>()
            .HasOne(q => q.Subject)
            .WithMany(s => s.Quizzes)
            .HasForeignKey(q => q.SubjectId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<TheoryGroup>()
            .HasOne(t => t.Subject)
            .WithMany(s => s.TheoryGroups)
            .HasForeignKey(t => t.SubjectId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Material>()
     .HasOne(m => m.Subject)
     .WithMany()
     .HasForeignKey(m => m.SubjectId)
     .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Material>()
            .HasOne(m => m.Lesson)
            .WithMany()
            .HasForeignKey(m => m.LessonId)
            .OnDelete(DeleteBehavior.SetNull);

        // Çalışma dərsə aiddir, dərs silinəndə çalışmaları da silinir
        modelBuilder.Entity<Exercise>()
            .HasOne(e => e.Lesson)
            .WithMany()
            .HasForeignKey(e => e.LessonId)
            .OnDelete(DeleteBehavior.Cascade);

        // Dərs silinəndə slaydları da silinir
        modelBuilder.Entity<Slide>()
            .HasOne(s => s.Lesson)
            .WithMany()
            .HasForeignKey(s => s.LessonId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}