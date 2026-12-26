using System.ComponentModel.DataAnnotations;

namespace EduGuard.Models;

public static class ConsultationStatuses
{
    public const string Pending = "Chờ xử lý";
    public const string InProgress = "Đang hỗ trợ";
    public const string Completed = "Hoàn thành";

    public static IReadOnlyList<string> All { get; } = Array.AsReadOnly(new[] { Pending, InProgress, Completed });

    // Existing records may predate the list of supported public statuses.
    public static string Display(string stored) => All.Contains(stored) ? stored : "Chưa xác định";
}

public class ConsultationStatusInput
{
    [Display(Name = "Trạng thái")]
    [Required(ErrorMessage = "Vui lòng chọn trạng thái.")]
    [AllowedValues(ConsultationStatuses.Pending, ConsultationStatuses.InProgress, ConsultationStatuses.Completed,
        ErrorMessage = "Trạng thái tư vấn không hợp lệ.")]
    public string? Status { get; set; }
}

public sealed class ConsultationCreateInput : ConsultationStatusInput
{
    [Display(Name = "Ghi chú nội bộ")]
    [Required(ErrorMessage = "Vui lòng nhập nội dung tư vấn.")]
    public string? Note { get; set; }
}

public sealed record ConsultationStudent(int Id, string Code, string FullName);
public sealed record SharedConsultation(DateTimeOffset? ConsultedAtUtc, string AdvisorName, string Status,
    string? Title, string? StudentQuestion, string? SharedResponse, string? NextAction, DateOnly? FollowUpDate, bool IsSimulation);

public sealed record ConsultationHistoryEntry(int Id, DateTimeOffset CreatedAtUtc, string Note, SharedConsultation Shared);
public sealed record ConsultationHistoryViewModel(ConsultationStudent Student, IReadOnlyList<ConsultationHistoryEntry> Entries);
public sealed record ConsultationCreateViewModel(ConsultationStudent Student, ConsultationCreateInput Input);
public sealed record ConsultationEditViewModel(int Id, int StudentId, string StudentName, ConsultationStatusInput Input);
