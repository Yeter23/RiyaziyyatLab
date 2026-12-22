namespace RiyaziyyatLab.Models;

public class SubjectListItem
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string Icon { get; set; } = "";
    public string Category { get; set; } = "";
    public int LessonCount { get; set; }
    public int MaterialCount { get; set; }
    public bool IsActive { get; set; } = true;
}

public class SubjectRequest
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string Icon { get; set; } = "";
    public string Category { get; set; } = "";
    public bool IsActive { get; set; } = true;
}

public class SetSubjectRequest
{
    public int? SubjectId { get; set; }
}