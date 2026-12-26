using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace EduGuard.Models;

public sealed class StudentInputViewModel
{
    [Display(Name = "Mã sinh viên")]
    [Required(ErrorMessage = "Nhập mã sinh viên.")]
    [StringLength(32, ErrorMessage = "Mã sinh viên tối đa 32 ký tự.")]
    public string Code { get; set; } = string.Empty;

    [Display(Name = "Họ và tên")]
    [Required(ErrorMessage = "Nhập họ và tên.")]
    [StringLength(200, ErrorMessage = "Họ và tên tối đa 200 ký tự.")]
    public string FullName { get; set; } = string.Empty;

    [Display(Name = "Chương trình")]
    [Required(ErrorMessage = "Nhập chương trình.")]
    [StringLength(200, ErrorMessage = "Chương trình tối đa 200 ký tự.")]
    public string Program { get; set; } = string.Empty;

    [Display(Name = "Khóa tuyển sinh")]
    [Range(1900, 2200, ErrorMessage = "Khóa tuyển sinh không hợp lệ.")]
    public int? AdmissionCohort { get; set; }

    [Display(Name = "Cố vấn học tập")]
    [Required(ErrorMessage = "Chọn cố vấn học tập.")]
    [Range(1, int.MaxValue, ErrorMessage = "Cố vấn học tập không hợp lệ.")]
    public int? AdvisorId { get; set; }

    [Display(Name = "Tài khoản sinh viên")]
    [Range(1, int.MaxValue, ErrorMessage = "Tài khoản sinh viên không hợp lệ.")]
    public int? AccountId { get; set; }
}

public sealed record StudentFormViewModel(
    int? StudentId,
    StudentInputViewModel Input,
    IReadOnlyList<SelectListItem> Advisors,
    IReadOnlyList<SelectListItem> StudentAccounts);
