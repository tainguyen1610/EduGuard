using Microsoft.AspNetCore.Mvc.Rendering;

namespace EduGuard.Models;

public sealed record StudentListViewModel(
    string? Search,
    string? Program,
    int? AdvisorId,
    int Page,
    int PageCount,
    int Total,
    IReadOnlyList<StudentListItem> Students,
    IReadOnlyList<SelectListItem> Programs,
    IReadOnlyList<SelectListItem> Advisors);

public sealed record StudentListItem(int Id, string Code, string FullName, string Program, string AdvisorName);
