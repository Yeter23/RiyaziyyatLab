namespace RiyaziyyatLab.Models;

public class ProgressState
{
    public List<Attempt> Attempts { get; set; } = new();
    public List<string> CompletedLessons { get; set; } = new();
}