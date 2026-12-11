namespace RiyaziyyatLab.Models
{
    public class ContentRoot
    {
        public int Version { get; set; }
        public int Release { get; set; }
        public List<Lesson> Lessons { get; set; } = new();
        public List<Question> Questions { get; set; } = new();
        public List<QuizQuestion> Quiz { get; set; } = new();
        public List<Material> Materials { get; set; } = new();
        public List<TheoryGroup> Theory { get; set; } = new();
    }
}
