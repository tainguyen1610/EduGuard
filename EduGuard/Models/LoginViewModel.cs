using System.ComponentModel.DataAnnotations;

namespace EduGuard.Models;

public sealed class LoginViewModel
{
    [Display(Name = "Tên đăng nhập")]
    [Required(ErrorMessage = "Nhập tên đăng nhập.")]
    [StringLength(128, ErrorMessage = "Tên đăng nhập tối đa 128 ký tự.")]
    public string UserName { get; set; } = string.Empty;

    [Display(Name = "Mật khẩu")]
    [DataType(DataType.Password)]
    [Required(ErrorMessage = "Nhập mật khẩu.")]
    [StringLength(1024, ErrorMessage = "Mật khẩu tối đa 1024 ký tự.")]
    public string Password { get; set; } = string.Empty;

    public string? ReturnUrl { get; set; }
}
