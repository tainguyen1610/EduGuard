namespace EduGuard.Models;

public class AcademicResult
{
    public int Id { get; set; }
    public int StudentId { get; set; }
    public required string Term { get; set; }
    public decimal? Gpa { get; set; }
    public decimal? CumulativeGpa { get; set; }
    public CreditException CreditException { get; set; }
    public string? CreditExceptionReason { get; set; }
    public int? CreditConfirmedById { get; set; }
    public DateTimeOffset? CreditConfirmedAtUtc { get; set; }
    public int? RegisteredCredits { get; set; }
    public int? FailedCredits { get; set; }

    public StudentProfile Student { get; set; } = null!;
}
