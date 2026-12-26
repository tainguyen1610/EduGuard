using EduGuard.Data;
using EduGuard.Models;
using EduGuard.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EduGuard.Controllers;

[Authorize(Roles = nameof(AccountRole.Admin))]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class CreditPoliciesController(AppDbContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Terms(CancellationToken ct) =>
        View(await db.ConfirmedAcademicTerms.AsNoTracking().OrderByDescending(t => t.Term).ToListAsync(ct));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmTerm([FromForm] string? term, CancellationToken ct)
    {
        term = term?.Trim();
        if (term is null || term.Length != 13 ||
            !System.Text.RegularExpressions.Regex.IsMatch(term, @"\A[0-9]{4}-[0-9]{4}-HK[12]\z") ||
            int.Parse(term.AsSpan(0, 4), System.Globalization.CultureInfo.InvariantCulture) + 1 !=
            int.Parse(term.AsSpan(5, 4), System.Globalization.CultureInfo.InvariantCulture))
            return BadRequest("Học kỳ phải có dạng 2025-2026-HK2.");
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var ready = await db.StudentProfiles.AnyAsync(ct) && !await db.StudentProfiles.AnyAsync(s =>
            !db.AcademicResults.Any(r => r.StudentId == s.Id && r.Term == term && r.Gpa >= 0 && r.Gpa <= 4
                && r.RegisteredCredits > 0 && r.FailedCredits >= 0 && r.FailedCredits <= r.RegisteredCredits), ct);
        if (!ready)
        {
            TempData["TermError"] = "Học kỳ chưa có kết quả hợp lệ cho toàn bộ sinh viên.";
            return RedirectToAction(nameof(Terms));
        }
        if (!await db.ConfirmedAcademicTerms.AnyAsync(t => t.Term == term, ct))
        {
            db.ConfirmedAcademicTerms.Add(new ConfirmedAcademicTerm { Term = term, ConfirmedAtUtc = DateTimeOffset.UtcNow });
            await db.SaveChangesAsync(ct);
        }
        await transaction.CommitAsync(ct);
        TempData["Success"] = "Đã xác nhận học kỳ đủ dữ liệu.";
        return RedirectToAction(nameof(Terms));
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct) =>
        View(await db.CreditPolicies.AsNoTracking().OrderBy(p => p.Program).ThenBy(p => p.Cohort).ToListAsync(ct));

    [HttpGet]
    public async Task<IActionResult> Edit([FromRoute] int? id, CancellationToken ct)
    {
        if (id is null) return View(new CreditPolicyInput());
        var policy = await db.CreditPolicies.AsNoTracking().SingleOrDefaultAsync(p => p.Id == id, ct);
        if (policy is null) return NotFound();
        ViewData["PolicyId"] = id;
        return View(new CreditPolicyInput
        {
            Program = policy.Program, Cohort = policy.Cohort == 0 ? null : policy.Cohort,
            TotalCredits = policy.TotalCredits, MainSemesters = policy.MainSemesters, IsVerified = policy.IsVerified,
            ApprovedOverloadLimit = policy.ApprovedOverloadLimit, AllowsUnderloadException = policy.AllowsUnderloadException,
            Source = policy.Source
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int? id, [FromForm] CreditPolicyInput input, CancellationToken ct)
    {
        ViewData["PolicyId"] = id;
        var saved = id is null ? null : await db.CreditPolicies.SingleOrDefaultAsync(p => p.Id == id, ct);
        if (id is not null && saved is null) return NotFound();
        if (!ModelState.IsValid) return View(input);
        var policy = new CreditPolicy
        {
            Program = input.Program.Trim(), Cohort = input.Cohort ?? 0,
            TotalCredits = input.TotalCredits, MainSemesters = input.MainSemesters, IsVerified = input.IsVerified,
            ApprovedOverloadLimit = input.ApprovedOverloadLimit, AllowsUnderloadException = input.AllowsUnderloadException,
            Source = input.Source?.Trim()
        };
        if ((policy.IsVerified || policy.ApprovedOverloadLimit.HasValue || policy.AllowsUnderloadException)
            && (!policy.IsVerified || string.IsNullOrWhiteSpace(policy.Source)))
            ModelState.AddModelError(string.Empty, "Cấu hình đã xác minh và ngoại lệ cần căn cứ đã duyệt.");
        if (policy.ApprovedOverloadLimit is int cap && cap <= policy.Maximum)
            ModelState.AddModelError(nameof(input.ApprovedOverloadLimit), "Trần ngoại lệ phải cao hơn trần thông thường.");
        if (await db.CreditPolicies.AnyAsync(p => p.Program == policy.Program && p.Cohort == policy.Cohort
                && (id == null || p.Id != id), ct))
            ModelState.AddModelError(string.Empty, "Chương trình đã có cấu hình cho khóa tuyển sinh này.");
        if (!ModelState.IsValid) return View(input);
        if (saved is null) db.Add(policy);
        else
        {
            policy.Id = saved.Id;
            db.Entry(saved).CurrentValues.SetValues(policy);
        }
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException e) when (e.InnerException is SqlException { Number: 2601 or 2627 })
        {
            ModelState.AddModelError(string.Empty, "Cấu hình vừa được tạo bởi yêu cầu khác.");
            return View(input);
        }
        TempData["Success"] = "Đã lưu cấu hình tín chỉ.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Anomalies(CancellationToken ct)
    {
        var policies = await db.CreditPolicies.AsNoTracking().ToListAsync(ct);
        var students = await db.StudentProfiles.AsNoTracking().OrderBy(p => p.Id).ToListAsync(ct);
        var results = await db.AcademicResults.AsNoTracking().OrderBy(r => r.Id).ToListAsync(ct);
        var issues = new List<AcademicAnomaly>();
        var byStudent = results.ToLookup(r => r.StudentId);
        foreach (var student in students)
        {
            var policy = CreditValidation.SelectPolicy(policies, student.Program, student.AdmissionCohort);
            if (string.IsNullOrWhiteSpace(student.Program)) issues.Add(new(null, student.Code, null, "Thiếu chương trình đào tạo."));
            else if (policy is null) issues.Add(new(null, student.Code, null, "Thiếu cấu hình tín chỉ của chương trình."));
            if (student.AdmissionCohort is null) issues.Add(new(null, student.Code, null, "Thiếu khóa tuyển sinh."));
            foreach (var group in byStudent[student.Id].GroupBy(r => r.Term, StringComparer.OrdinalIgnoreCase))
            foreach (var r in group)
            {
                void Add(string message) => issues.Add(new(r.Id, student.Code, r.Term, message));
                if (r.Gpa is < 0 or > 4 || r.CumulativeGpa is < 0 or > 4) Add("GPA ngoài khoảng 0–4.");
                if (r.RegisteredCredits < 0 || r.FailedCredits < 0) Add("Tín chỉ âm.");
                if (r.FailedCredits > r.RegisteredCredits) Add("Tín chỉ trượt vượt tín chỉ đăng ký.");
                if (group.Count() > 1) Add("Kết quả trùng học kỳ.");
                if (r.Gpa is null || r.RegisteredCredits is null || r.FailedCredits is null) Add("Thiếu dữ liệu kết quả học kỳ.");
                if (policy is null || r.RegisteredCredits is not int credits) continue;
                var confirmed = r.CreditConfirmedById is not null && r.CreditConfirmedAtUtc is not null && !string.IsNullOrWhiteSpace(r.CreditExceptionReason);
                if (credits > policy.Maximum)
                    Add($"Đăng ký {credits} tín chỉ, vượt trần {policy.Maximum}." +
                        (confirmed && r.CreditException == CreditException.Overload && CreditValidation.Check(policy, credits,
                            r.CreditException, true, r.CreditExceptionReason) is null
                            ? " Có xác nhận và ngoại lệ hợp lệ." : " Chưa có xác nhận và ngoại lệ hợp lệ."));
                if (credits < policy.Minimum && !(confirmed &&
                    (r.CreditException == CreditException.FinalTerm ||
                     (r.CreditException == CreditException.Underload && policy.IsVerified && policy.AllowsUnderloadException))))
                    Add($"Đăng ký {credits} tín chỉ, dưới mức tối thiểu {policy.Minimum}.");
            }
        }
        return View(issues.OrderByDescending(i => i.ResultId.HasValue).ThenByDescending(i => i.ResultId).ToList());
    }
}
