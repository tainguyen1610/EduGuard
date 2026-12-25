using System.Globalization;
using EduGuard.Services;

namespace EduGuard.Models;

public sealed record RiskAssessmentViewModel(RiskAssessment Assessment)
{
    public string Label => LabelFor(Assessment.Level);

    public static string LabelFor(RiskLevel level) => level switch
    {
        RiskLevel.Low => "Thấp",
        RiskLevel.Medium => "Trung bình",
        RiskLevel.High => "Cao",
        _ => "Chưa đủ dữ liệu"
    };

    public string BadgeClass => Assessment.Level switch
    {
        RiskLevel.Low => "risk-badge-low",
        RiskLevel.Medium => "risk-badge-medium",
        RiskLevel.High => "risk-badge-high",
        _ => "risk-badge-insufficient"
    };

    public string? RatioText =>
        Assessment.FailedCreditRatio?.ToString("0.##########%", CultureInfo.GetCultureInfo("vi-VN"));

    public static string Describe(RiskReason reason) => reason switch
    {
        RiskReason.MissingGpa => "Thiếu GPA.",
        RiskReason.GpaOutOfRange => "GPA nằm ngoài khoảng 0 đến 4.",
        RiskReason.MissingRegisteredCredits => "Thiếu tín chỉ đăng ký.",
        RiskReason.NegativeRegisteredCredits => "Tín chỉ đăng ký là số âm.",
        RiskReason.ZeroRegisteredCredits => "Tín chỉ đăng ký bằng 0.",
        RiskReason.MissingFailedCredits => "Thiếu tín chỉ trượt.",
        RiskReason.NegativeFailedCredits => "Tín chỉ trượt là số âm.",
        RiskReason.FailedCreditsExceedRegisteredCredits => "Tín chỉ trượt vượt tín chỉ đăng ký.",
        RiskReason.HighGpaRisk => "GPA dưới 2,0.",
        RiskReason.MediumGpaRisk => "GPA từ 2,0 đến dưới 2,5.",
        RiskReason.LowGpaRisk => "GPA từ 2,5 trở lên.",
        RiskReason.HighFailedCreditRisk => "Tỷ lệ tín chỉ trượt trên 20%.",
        RiskReason.MediumFailedCreditRisk => "Tỷ lệ tín chỉ trượt từ 10% đến 20%.",
        RiskReason.LowFailedCreditRisk => "Tỷ lệ tín chỉ trượt dưới 10%.",
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, null)
    };
}

public sealed record AssessedAcademicResultViewModel(AcademicResultViewModel Result, RiskAssessmentViewModel Risk);
