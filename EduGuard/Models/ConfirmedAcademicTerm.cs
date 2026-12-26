namespace EduGuard.Models;

public sealed class ConfirmedAcademicTerm
{
    public required string Term { get; set; }
    public DateTimeOffset ConfirmedAtUtc { get; set; }
}
