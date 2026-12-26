using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace EduGuard.Models;

public sealed class AcademicResultInputViewModel : IValidatableObject
{
    [Display(Name = "Sinh viên")]
    [Required(ErrorMessage = "Chọn sinh viên.")]
    [Range(1, int.MaxValue, ErrorMessage = "Sinh viên không hợp lệ.")]
    public int? StudentId { get; set; }

    [Display(Name = "Học kỳ")]
    [Required(ErrorMessage = "Nhập học kỳ.")]
    [StringLength(32, ErrorMessage = "Học kỳ tối đa 32 ký tự.")]
    public string Term { get; set; } = string.Empty;

    [Display(Name = "GPA")]
    [StringLength(16, ErrorMessage = "GPA tối đa 16 ký tự.")]
    public string? Gpa { get; set; }

    [Display(Name = "GPA tích lũy")]
    [StringLength(16)]
    public string? CumulativeGpa { get; set; }

    [EnumDataType(typeof(CreditException))]
    public CreditException Exception { get; set; }
    [StringLength(400)]
    public string? ExceptionReason { get; set; }
    public bool Confirmed { get; set; }

    [Display(Name = "Tín chỉ đăng ký")]
    [Range(0, int.MaxValue, ErrorMessage = "Tín chỉ đăng ký phải là số nguyên không âm.")]
    public int? RegisteredCredits { get; set; }

    [Display(Name = "Tín chỉ trượt")]
    [Range(0, int.MaxValue, ErrorMessage = "Tín chỉ trượt phải là số nguyên không âm.")]
    public int? FailedCredits { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!string.IsNullOrWhiteSpace(Gpa) && ParseGpa() is null)
        {
            yield return new ValidationResult("GPA phải từ 0 đến 4 và có tối đa 4 chữ số thập phân.", [nameof(Gpa)]);
        }

        if (!string.IsNullOrWhiteSpace(CumulativeGpa) && ParseScore(CumulativeGpa) is null)
            yield return new ValidationResult("GPA tích lũy phải từ 0 đến 4, tối đa 4 chữ số thập phân.", [nameof(CumulativeGpa)]);

        if (FailedCredits > RegisteredCredits)
        {
            yield return new ValidationResult("Tín chỉ trượt không được vượt quá tín chỉ đăng ký.", [nameof(FailedCredits)]);
        }
    }

    internal decimal? ParseGpa() => ParseScore(Gpa);
    internal decimal? ParseCumulativeGpa() => ParseScore(CumulativeGpa);

    private static decimal? ParseScore(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return null;
        }

        var normalized = input.Trim().Replace(',', '.');
        var separator = normalized.IndexOf('.');
        if (separator >= 0 && normalized.Length - separator - 1 > 4)
        {
            return null;
        }

        return decimal.TryParse(normalized, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var gpa)
            && gpa is >= 0 and <= 4 ? gpa : null;
    }
}

public sealed record AcademicResultFormViewModel(int? ResultId, AcademicResultInputViewModel Input,
    IReadOnlyList<SelectListItem> Students);
