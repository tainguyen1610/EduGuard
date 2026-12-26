using System.ComponentModel.DataAnnotations;
using System.Globalization;
using EduGuard.Services;

namespace EduGuard.Models;

public class AssessmentTerm : IValidatableObject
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

    [StringLength(MaxNumberLength, ErrorMessage = "GPA tích lũy quá dài.")]
    public string? CumulativeGpa { get; set; }

    internal decimal? GpaValue => ParseDecimal(Gpa);
    public decimal? CumulativeValue => ParseDecimal(CumulativeGpa);

    protected static decimal? ParseDecimal(string? text) => decimal.TryParse(text?.Trim().Replace(',', '.'),
        NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture,
        out var value) ? value : null;

    internal int? RegisteredValue => ParseCreditCount(RegisteredCredits);
    internal int? FailedValue => ParseCreditCount(FailedCredits);

    private static int? ParseCreditCount(string? text) => int.TryParse(text?.Trim(), NumberStyles.AllowLeadingSign,
        CultureInfo.InvariantCulture, out var value) ? value : null;

    public virtual IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!string.IsNullOrWhiteSpace(CumulativeGpa) && CumulativeValue is not (>= 0 and <= 4))
            yield return new ValidationResult("GPA tích lũy phải trong khoảng 0–4.", [nameof(CumulativeGpa)]);
        if (!string.IsNullOrWhiteSpace(Gpa) && GpaValue is null)
            yield return new ValidationResult("Nhập GPA bằng số, ví dụ 2,75 hoặc 2.75.", [nameof(Gpa)]);
        if (!string.IsNullOrWhiteSpace(RegisteredCredits) && RegisteredValue is null)
            yield return new ValidationResult("Nhập số nguyên hợp lệ cho tín chỉ đăng ký.", [nameof(RegisteredCredits)]);
        if (!string.IsNullOrWhiteSpace(FailedCredits) && FailedValue is null)
            yield return new ValidationResult("Nhập số nguyên hợp lệ cho tín chỉ trượt.", [nameof(FailedCredits)]);
    }
}

public sealed class SelfAssessmentInput : AssessmentTerm
{
    public List<AssessmentTerm> Terms { get; set; } = [];
    [StringLength(80, ErrorMessage = "Phương thức xét tuyển tối đa 80 ký tự.")]
    public string? AdmissionMethod { get; set; }
    [StringLength(MaxNumberLength, ErrorMessage = "Điểm xét tuyển quá dài.")]
    public string? AdmissionScore { get; set; }
    [Range(0, int.MaxValue, ErrorMessage = "Tín chỉ nợ phải là số nguyên không âm.")]
    public int? Debt { get; set; }
    [Range(0, int.MaxValue, ErrorMessage = "Tín chỉ dự kiến phải là số nguyên không âm.")]
    public int? Planned { get; set; }
    [Range(0, int.MaxValue, ErrorMessage = "Số học phần nhóm thấp phải không âm.")]
    public int? LowCourses { get; set; }
    [Range(0, int.MaxValue, ErrorMessage = "Số học phần nhóm trung bình phải không âm.")]
    public int? MediumCourses { get; set; }
    [Range(0, int.MaxValue, ErrorMessage = "Số học phần nhóm cao phải không âm.")]
    public int? HighCourses { get; set; }

    public override IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        foreach (var error in base.Validate(context)) yield return error;
        if (!string.IsNullOrWhiteSpace(AdmissionScore) && ParseDecimal(AdmissionScore) is not >= 0)
            yield return new ValidationResult("Điểm xét tuyển phải là số không âm.", [nameof(AdmissionScore)]);
        if (Terms.Count > 32)
            yield return new ValidationResult("Nhập tối đa 32 học kỳ.", [nameof(Terms)]);
        for (var i = 0; i + 1 < Terms.Count; i++)
        {
            var term = Terms[i];
            if (term.GpaValue is < 0 or > 4)
                yield return new ValidationResult($"Học kỳ {i + 1}: GPA phải trong khoảng 0–4.", [nameof(Terms)]);
            if (term.RegisteredValue < 0 || term.FailedValue < 0 || term.FailedValue > term.RegisteredValue)
                yield return new ValidationResult($"Học kỳ {i + 1}: kiểm tra lại số tín chỉ đăng ký và tín chỉ trượt.", [nameof(Terms)]);
        }
    }
}

public sealed record SelfAssessmentReport(decimal? Gpa, int? RegisteredCredits, int? FailedCredits,
    RiskAssessmentViewModel Risk, StudyRecommendation Recommendation);

public sealed record SelfAssessmentViewModel(SelfAssessmentInput Input, SelfAssessmentReport? Report = null);
