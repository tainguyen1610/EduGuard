namespace EduGuard.Models;

public class StudentProfile
{
    public int Id { get; set; }
    public required string Code { get; set; }
    public required string FullName { get; set; }
    public required string Program { get; set; }
    public int? AdmissionCohort { get; set; }
    public int AdvisorId { get; set; }
    public int? AccountId { get; set; }

    public Account Advisor { get; set; } = null!;
    public Account? Account { get; set; }
}
