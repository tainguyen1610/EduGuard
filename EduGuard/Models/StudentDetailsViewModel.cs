namespace EduGuard.Models;

public sealed record StudentDetailsViewModel(
    int Id, string Code, string FullName, string Program, string AdvisorName, string? AccountUserName);
