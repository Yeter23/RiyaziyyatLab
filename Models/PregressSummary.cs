namespace RiyaziyyatLab.Models;

public record ProgressSummary(int TotalAttempts, int CorrectAttempts, int CompletedLessons)
{
    public int Accuracy =>
        TotalAttempts == 0 ? 0 : (int)Math.Round(CorrectAttempts * 100.0 / TotalAttempts);
}
