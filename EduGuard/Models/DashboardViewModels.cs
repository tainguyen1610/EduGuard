using System.Globalization;
using EduGuard.Services;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace EduGuard.Models;

public sealed record DashboardStudent(int Id, string Code, string FullName);

public sealed record DashboardAttentionItem(DashboardStudent Student, int? ResultId, RiskAssessmentViewModel Risk);

public sealed record DashboardRiskBand(RiskLevel Level, int Count, decimal Percentage, decimal Start, decimal End)
{
    public string Label => RiskAssessmentViewModel.LabelFor(Level);
    public string PercentageText => (Percentage / 100m).ToString("0.##%", CultureInfo.GetCultureInfo("vi-VN"));

    internal string ChartSegment => FormattableString.Invariant(
        $"var(--dashboard-risk-{Level.ToString().ToLowerInvariant()}) {Start:0.######}% {End:0.######}%");
}

public sealed record CohortDashboardViewModel(string? Term, RiskLevel? Risk, int TotalStudents,
    IReadOnlyList<SelectListItem> Terms, IReadOnlyList<DashboardRiskBand> Distribution,
    IReadOnlyList<DashboardAttentionItem> Attention)
{
    public string? DonutBackground => TotalStudents == 0
        ? null
        : $"conic-gradient({string.Join(", ", Distribution.Select(band => band.ChartSegment))})";
}

public sealed record DashboardTermResult(int Id, string Term, decimal? Gpa, int? RegisteredCredits, int? FailedCredits)
{
    public string GpaText => Gpa?.ToString("0.##", CultureInfo.GetCultureInfo("vi-VN")) ?? "Chưa có dữ liệu";
    public string RegisteredText => RegisteredCredits?.ToString(CultureInfo.InvariantCulture) ?? "Chưa có dữ liệu";
    public string FailedText => FailedCredits?.ToString(CultureInfo.InvariantCulture) ?? "Chưa có dữ liệu";
}

public sealed record StudentDashboardViewModel(DashboardStudent? Student, string? Term,
    IReadOnlyList<SelectListItem> Terms, DashboardTermResult? CurrentResult,
    IReadOnlyList<DashboardTermResult> History, RiskAssessmentViewModel Risk, StudyRecommendation? Recommendation);
