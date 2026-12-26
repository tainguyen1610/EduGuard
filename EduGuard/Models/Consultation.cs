namespace EduGuard.Models;

public class Consultation
{
    public int Id { get; set; }
    public int StudentId { get; set; }
    public int AdvisorId { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public required string Note { get; set; }
    public required string Status { get; set; }
    public bool IsSimulation { get; set; }
    public string? SimulationKey { get; set; }
    public string? Title { get; set; }
    public DateTimeOffset? ConsultedAtUtc { get; set; }
    public string? StudentQuestion { get; set; }
    public string? SharedResponse { get; set; }
    public string? NextAction { get; set; }
    public DateOnly? FollowUpDate { get; set; }

    public StudentProfile Student { get; set; } = null!;
    public Account Advisor { get; set; } = null!;
}
