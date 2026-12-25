using System.Globalization;
using System.Security.Claims;
using EduGuard.Data;
using EduGuard.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EduGuard.Controllers;

[Authorize(Roles = nameof(AccountRole.Admin) + "," + nameof(AccountRole.Advisor) + "," + nameof(AccountRole.Student))]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class StudentsController(AppDbContext db) : Controller
{
    private const int PageSize = 10;

    [HttpGet]
    public async Task<IActionResult> Index(string? search, string? program, int? advisorId, int pageNumber = 1,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetAccountId(out var accountId))
        {
            return Forbid();
        }

        search = search?.Trim();
        program = program?.Trim();
        if (!ModelState.IsValid || search?.Length > 200 || program?.Length > 200)
        {
            return BadRequest();
        }

        var visible = VisibleStudents(accountId);
        var filtered = visible;
        if (!string.IsNullOrEmpty(search))
        {
            filtered = filtered.Where(student => student.Code.Contains(search) || student.FullName.Contains(search));
        }

        if (!string.IsNullOrEmpty(program))
        {
            filtered = filtered.Where(student => student.Program == program);
        }

        if (advisorId is not null)
        {
            filtered = filtered.Where(student => student.AdvisorId == advisorId);
        }

        var total = await filtered.CountAsync(cancellationToken);
        var pageCount = Math.Max(1, (int)Math.Ceiling((double)total / PageSize));
        var page = Math.Clamp(pageNumber, 1, pageCount);
        var students = await filtered
            .OrderBy(student => student.Code).ThenBy(student => student.Id)
            .Skip((page - 1) * PageSize).Take(PageSize)
            .Select(student => new StudentListItem(student.Id, student.Code, student.FullName,
                student.Program, student.Advisor.DisplayName))
            .ToListAsync(cancellationToken);

        var programs = await visible.Select(student => student.Program).Distinct().OrderBy(name => name)
            .ToListAsync(cancellationToken);
        var advisors = await visible.Select(student => new { student.AdvisorId, student.Advisor.DisplayName })
            .Distinct().OrderBy(advisor => advisor.DisplayName).ThenBy(advisor => advisor.AdvisorId)
            .ToListAsync(cancellationToken);

        return View(new StudentListViewModel(search, program, advisorId, page, pageCount, total, students,
            programs.Select(name => new SelectListItem(name, name)).ToList(),
            advisors.Select(advisor => new SelectListItem(advisor.DisplayName,
                advisor.AdvisorId.ToString(CultureInfo.InvariantCulture))).ToList()));
    }

    [HttpGet]
    public async Task<IActionResult> Details([FromRoute] int id, CancellationToken cancellationToken)
    {
        if (!TryGetAccountId(out var accountId))
        {
            return Forbid();
        }

        var mayViewAccount = User.IsInRole(nameof(AccountRole.Admin)) || User.IsInRole(nameof(AccountRole.Student));
        var student = await VisibleStudents(accountId)
            .Where(student => student.Id == id)
            .Select(student => new StudentDetailsViewModel(student.Id, student.Code, student.FullName, student.Program,
                student.Advisor.DisplayName, mayViewAccount && student.Account != null ? student.Account.UserName : null))
            .SingleOrDefaultAsync(cancellationToken);

        return student is null ? NotFound() : View(student);
    }

    [HttpGet]
    [Authorize(Roles = nameof(AccountRole.Admin))]
    public async Task<IActionResult> Create(CancellationToken cancellationToken) =>
        View(await BuildFormAsync(new StudentInputViewModel(), null, cancellationToken));

    [HttpPost]
    [Authorize(Roles = nameof(AccountRole.Admin))]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Create([FromForm, Bind(Prefix = nameof(StudentFormViewModel.Input))] StudentInputViewModel input,
        CancellationToken cancellationToken) =>
        SaveAsync(input, null, cancellationToken);

    [HttpGet]
    [Authorize(Roles = nameof(AccountRole.Admin))]
    public async Task<IActionResult> Edit([FromRoute] int id, CancellationToken cancellationToken)
    {
        var input = await db.StudentProfiles.AsNoTracking().Where(student => student.Id == id)
            .Select(student => new StudentInputViewModel
            {
                Code = student.Code,
                FullName = student.FullName,
                Program = student.Program,
                AdvisorId = student.AdvisorId,
                AccountId = student.AccountId
            })
            .SingleOrDefaultAsync(cancellationToken);

        return input is null ? NotFound() : View(await BuildFormAsync(input, id, cancellationToken));
    }

    [HttpPost]
    [Authorize(Roles = nameof(AccountRole.Admin))]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int id,
        [FromForm, Bind(Prefix = nameof(StudentFormViewModel.Input))] StudentInputViewModel input,
        CancellationToken cancellationToken)
    {
        var student = await db.StudentProfiles.SingleOrDefaultAsync(student => student.Id == id, cancellationToken);
        return student is null ? NotFound() : await SaveAsync(input, student, cancellationToken);
    }

    private bool TryGetAccountId(out int accountId) =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), NumberStyles.None,
            CultureInfo.InvariantCulture, out accountId) && accountId > 0;

    private IQueryable<StudentProfile> VisibleStudents(int accountId)
    {
        var profiles = db.StudentProfiles.AsNoTracking();
        if (User.IsInRole(nameof(AccountRole.Admin)))
        {
            return profiles;
        }

        return User.IsInRole(nameof(AccountRole.Advisor))
            ? profiles.Where(student => student.AdvisorId == accountId)
            : profiles.Where(student => student.AccountId == accountId);
    }

    private async Task<IActionResult> SaveAsync(StudentInputViewModel input, StudentProfile? student,
        CancellationToken cancellationToken)
    {
        var studentId = student?.Id;
        var viewName = student is null ? nameof(Create) : nameof(Edit);

        if (ModelState.IsValid)
        {
            await ValidateAssignmentAsync(input, studentId, cancellationToken);
        }

        if (!ModelState.IsValid)
        {
            return View(viewName, await BuildFormAsync(input, studentId, cancellationToken));
        }

        var advisorId = input.AdvisorId.GetValueOrDefault();
        if (student is null)
        {
            student = new StudentProfile
            {
                Code = input.Code.Trim(),
                FullName = input.FullName.Trim(),
                Program = input.Program.Trim(),
                AdvisorId = advisorId,
                AccountId = input.AccountId
            };
            db.StudentProfiles.Add(student);
        }
        else
        {
            student.Code = input.Code.Trim();
            student.FullName = input.FullName.Trim();
            student.Program = input.Program.Trim();
            student.AdvisorId = advisorId;
            student.AccountId = input.AccountId;
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return NotFound();
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 or 547 })
        {
            await ValidateAssignmentAsync(input, studentId, cancellationToken);
            if (ModelState.IsValid)
            {
                ModelState.AddModelError(string.Empty, "Dữ liệu liên kết vừa thay đổi. Kiểm tra thông tin và thử lại.");
            }

            return View(viewName, await BuildFormAsync(input, studentId, cancellationToken));
        }

        return RedirectToAction(nameof(Details), new { id = student.Id });
    }

    private async Task ValidateAssignmentAsync(StudentInputViewModel input, int? studentId,
        CancellationToken cancellationToken)
    {
        var others = db.StudentProfiles.Where(student => studentId == null || student.Id != studentId);
        var code = input.Code.Trim();
        if (await others.AnyAsync(student => student.Code == code, cancellationToken))
        {
            ModelState.AddModelError("Input." + nameof(input.Code), "Mã sinh viên đã được sử dụng.");
        }

        if (!await db.Accounts.AnyAsync(account => account.Id == input.AdvisorId && account.Role == AccountRole.Advisor,
            cancellationToken))
        {
            ModelState.AddModelError("Input." + nameof(input.AdvisorId), "Chọn tài khoản có vai trò cố vấn.");
        }

        if (input.AccountId is int accountId)
        {
            if (!await db.Accounts.AnyAsync(account => account.Id == accountId && account.Role == AccountRole.Student,
                cancellationToken))
            {
                ModelState.AddModelError("Input." + nameof(input.AccountId), "Chọn tài khoản có vai trò sinh viên.");
            }
            else if (await others.AnyAsync(student => student.AccountId == accountId, cancellationToken))
            {
                ModelState.AddModelError("Input." + nameof(input.AccountId), "Tài khoản đã gắn với hồ sơ khác.");
            }
        }
    }

    private async Task<StudentFormViewModel> BuildFormAsync(StudentInputViewModel input, int? id,
        CancellationToken cancellationToken)
    {
        var advisors = await AccountOptionsAsync(db.Accounts.Where(account => account.Role == AccountRole.Advisor),
            cancellationToken);
        var availableStudents = db.Accounts.Where(account => account.Role == AccountRole.Student
            && !db.StudentProfiles.Any(student => student.AccountId == account.Id && (id == null || student.Id != id)));

        return new StudentFormViewModel(id, input, advisors, await AccountOptionsAsync(availableStudents, cancellationToken));
    }

    private static async Task<IReadOnlyList<SelectListItem>> AccountOptionsAsync(IQueryable<Account> query,
        CancellationToken cancellationToken)
    {
        var accounts = await query.OrderBy(account => account.DisplayName).ThenBy(account => account.Id)
            .Select(account => new { account.Id, account.DisplayName, account.UserName })
            .ToListAsync(cancellationToken);

        return accounts.Select(account => new SelectListItem($"{account.DisplayName} ({account.UserName})",
            account.Id.ToString(CultureInfo.InvariantCulture))).ToList();
    }
}
