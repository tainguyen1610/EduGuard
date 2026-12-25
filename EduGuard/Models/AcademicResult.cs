namespace EduGuard.Models;

public class AcademicResult
{
    public int Id { get; set; }
    public int StudentId { get; set; }
    public required string Term { get; set; }
    public decimal? Gpa { get; set; }
    public int? RegisteredCredits { get; set; }
    public int? FailedCredits { get; set; }

    public StudentProfile Student { get; set; } = null!;
}
