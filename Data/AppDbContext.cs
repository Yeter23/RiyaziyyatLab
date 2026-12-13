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



    }
}