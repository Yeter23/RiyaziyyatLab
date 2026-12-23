namespace RiyaziyyatLab.Models;

public class TheoryItemInput
{
    public int? Id { get; set; }
    public string Title { get; set; } = "";     // sual mətni ($...$ riyazi işarələr)
    public string LessonId { get; set; } = "";  // sualın aid olduğu dərs
}

public class TheoryGroupInput
{
    public int? Id { get; set; }
    public string Title { get; set; } = "";     // məsələn: Kollokvium I
    public List<TheoryItemInput> Items { get; set; } = new();
}

public class TheoryDeckRequest
{
    public List<TheoryGroupInput> Groups { get; set; } = new();
}

public class TheoryDeckData : TheoryDeckRequest
{
    public int SubjectId { get; set; }
    public string SubjectName { get; set; } = "";
}