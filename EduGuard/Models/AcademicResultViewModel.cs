using System.Globalization;
using EduGuard.Services;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace EduGuard.Models;

public sealed record AcademicResultViewModel(int Id, int StudentId, string StudentCode, string StudentName,
    string Term, decimal? Gpa, int? RegisteredCredits, int? FailedCredits)
{
    private const string Missing = "Chưa có dữ liệu";

    public string GpaText => Gpa?.ToString("0.##", CultureInfo.GetCultureInfo("vi-VN")) ?? Missing;
    public string RegisteredCreditsText => RegisteredCredits?.ToString(CultureInfo.InvariantCulture) ?? Missing;
    public string FailedCreditsText => FailedCredits?.ToString(CultureInfo.InvariantCulture) ?? Missing;

    // Edit forms must round-trip the stored precision even though read-only views display two places.
    internal static string? FormatGpa(decimal? gpa) =>
        gpa?.ToString("0.####", CultureInfo.GetCultureInfo("vi-VN"));
}

public sealed record AcademicResultsListViewModel(string? Search, string? Term, int? StudentId, string? StudentLabel,
    int Page, int PageCount, int Total, IReadOnlyList<AssessedAcademicResultViewModel> Results,
    IReadOnlyList<SelectListItem> Terms);

public sealed record AcademicResultDetailsViewModel(AssessedAcademicResultViewModel AssessedResult,
    StudyRecommendation Recommendation);
