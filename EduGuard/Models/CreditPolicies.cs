using System.ComponentModel.DataAnnotations;

namespace EduGuard.Models;

public sealed class CreditPolicy
{
    public int Id { get; set; }
    public required string Program { get; set; }
    public int Cohort { get; set; } // Zero denotes a program default.
    public int TotalCredits { get; set; }
    public int MainSemesters { get; set; }
    public bool IsVerified { get; set; }
    public int? ApprovedOverloadLimit { get; set; }
    public bool AllowsUnderloadException { get; set; }
    public string? Source { get; set; }
    public decimal Average => (decimal)TotalCredits / MainSemesters;
    public int Minimum => (int)Math.Ceiling(Average * 2 / 3);
    public int Maximum => (int)Math.Floor(Average * 3 / 2);
}

public sealed class CreditPolicyInput
{
    [Required, StringLength(200)] public string Program { get; set; } = "";
    [Range(1900, 2200)] public int? Cohort { get; set; }
    [Range(1, 1000)] public int TotalCredits { get; set; }
    [Range(1, 50)] public int MainSemesters { get; set; } = 8;
    public bool IsVerified { get; set; }
    [Range(1, 1000)] public int? ApprovedOverloadLimit { get; set; }
    public bool AllowsUnderloadException { get; set; }
    [StringLength(400)] public string? Source { get; set; }
}

public enum CreditException { None, FinalTerm, Underload, Overload }

public sealed record AcademicAnomaly(int? ResultId, string StudentCode, string? Term, string Description);
