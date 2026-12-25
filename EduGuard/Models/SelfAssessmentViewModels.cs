using System.ComponentModel.DataAnnotations;
using System.Globalization;
using EduGuard.Services;

namespace EduGuard.Models;

public sealed class SelfAssessmentInput : IValidatableObject
{
    // Within this length every accepted decimal can be represented without rounding.
    public const int MaxNumberLength = 28;

    [Display(Name = "GPA")]
    [StringLength(MaxNumberLength, ErrorMessage = "GPA quá dài.")]
    public string? Gpa { get; set; }

    [Display(Name = "Tín chỉ đăng ký")]
    [StringLength(MaxNumberLength, ErrorMessage = "Số tín chỉ đăng ký quá dài.")]
    public string? RegisteredCredits { get; set; }

    [Display(Name = "Tín chỉ trượt")]
    [StringLength(MaxNumberLength, ErrorMessage = "Số tín chỉ trượt quá dài.")]
    public string? FailedCredits { get; set; }

    internal decimal? GpaValue => decimal.TryParse(Gpa?.Trim().Replace(',', '.'),
        NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture,
        out var value) ? value : null;

    internal int? RegisteredValue => ParseCreditCount(RegisteredCredits);
    internal int? FailedValue => ParseCreditCount(FailedCredits);

    private static int? ParseCreditCount(string? text) => int.TryParse(text?.Trim(), NumberStyles.AllowLeadingSign,
        CultureInfo.InvariantCulture, out var value) ? value : null;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!string.IsNullOrWhiteSpace(Gpa) && GpaValue is null)
            yield return new ValidationResult("Nhập GPA bằng số, ví dụ 2,75 hoặc 2.75.", [nameof(Gpa)]);
        if (!string.IsNullOrWhiteSpace(RegisteredCredits) && RegisteredValue is null)
            yield return new ValidationResult("Nhập số nguyên hợp lệ cho tín chỉ đăng ký.", [nameof(RegisteredCredits)]);
        if (!string.IsNullOrWhiteSpace(FailedCredits) && FailedValue is null)
            yield return new ValidationResult("Nhập số nguyên hợp lệ cho tín chỉ trượt.", [nameof(FailedCredits)]);
    }
}

public sealed record SelfAssessmentReport(decimal? Gpa, int? RegisteredCredits, int? FailedCredits,
    RiskAssessmentViewModel Risk, StudyRecommendation Recommendation);

public sealed record SelfAssessmentViewModel(SelfAssessmentInput Input, SelfAssessmentReport? Report = null);
