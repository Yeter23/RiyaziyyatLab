using System;

namespace RiyaziyyatLab.Models
{
    public class Attempt
    {
        public int Id { get; set; }
        public string QuestionId { get; set; } = string.Empty;
        public string LessonId { get; set; } = string.Empty;
        public bool IsCorrect { get; set; }
        public DateTime At { get; set; } = DateTime.Now;
        public Question? Question { get; set; }
    }
}