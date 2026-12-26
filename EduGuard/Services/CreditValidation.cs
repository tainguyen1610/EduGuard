using EduGuard.Models;

namespace EduGuard.Services;

public static class CreditValidation
{
    public static CreditPolicy? SelectPolicy(IEnumerable<CreditPolicy> policies, string program, int? cohort) =>
        policies.Where(p => string.Equals(p.Program.Trim(), program.Trim(), StringComparison.OrdinalIgnoreCase)
            && (p.Cohort == 0 || p.Cohort == cohort)).OrderByDescending(p => p.Cohort).FirstOrDefault();

    public static string? Check(CreditPolicy? policy, int? credits, CreditException kind, bool confirmed, string? reason)
    {
        if (!Enum.IsDefined(kind))
            return "Loại xác nhận không hợp lệ.";
        if (kind != CreditException.None && (!confirmed || string.IsNullOrWhiteSpace(reason)))
            return "Hãy xác nhận và nhập lý do hoặc căn cứ đã được duyệt.";
        if (credits is not int count)
            return kind == CreditException.None ? null : "Cần nhập tín chỉ đăng ký để xác nhận.";
        if (policy is null)
            return kind == CreditException.None ? null : "Chưa có cấu hình tín chỉ cho chương trình này.";
        if (count > policy.Maximum)
        {
            if (kind != CreditException.Overload || !policy.IsVerified || policy.ApprovedOverloadLimit is not int cap || count > cap)
                return $"Tín chỉ đăng ký vượt mức tối đa {policy.Maximum}. Chỉ được lưu với xác nhận, lý do và ngoại lệ đã duyệt bao phủ mức đăng ký.";
            return null;
        }
        if (kind == CreditException.Overload || (kind == CreditException.Underload && (!policy.IsVerified || !policy.AllowsUnderloadException)))
            return "Ngoại lệ không áp dụng theo cấu hình của chương trình.";
        if (count < policy.Minimum && kind == CreditException.None && !confirmed)
            return $"Tín chỉ đăng ký dưới mức tối thiểu {policy.Minimum}. Xác nhận đã đọc cảnh báo hoặc xác nhận kỳ cuối/ngoại lệ với căn cứ.";
        return null;
    }
}
