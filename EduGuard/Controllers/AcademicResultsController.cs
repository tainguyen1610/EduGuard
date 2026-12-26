using System.Globalization;
using EduGuard.Data;
using EduGuard.Models;
using EduGuard.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EduGuard.Controllers;

[Authorize(Roles = nameof(AccountRole.Admin) + "," + nameof(AccountRole.Advisor) + "," + nameof(AccountRole.Student))]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class AcademicResultsController(AppDbContext db, RiskAssessmentService riskService,
    RecommendationService recommendations) : Controller
{
    private const int PageSize = 10;
    private const string InputPrefix = nameof(AcademicResultFormViewModel.Input);

    [HttpGet]
    public async Task<IActionResult> Index(string? search, string? term, int? studentId, int pageNumber = 1,
        CancellationToken cancellationToken = default)
    {
        if (!User.TryGetAccountId(out var accountId))
        {
            return Forbid();
        }

        search = search?.Trim();
        term = term?.Trim();
        if (!ModelState.IsValid || search?.Length > 200 || term?.Length > 32)
        {
            return BadRequest();
        }

        var students = db.StudentProfiles.AsNoTracking().VisibleTo(User, accountId);
        string? studentLabel = null;
        if (studentId is int selected)
        {
            students = students.Where(student => student.Id == selected);
            studentLabel = await students.Select(student => student.Code + " · " + student.FullName)
                .SingleOrDefaultAsync(cancellationToken);
            if (studentLabel is null)
            {
                return NotFound();
            }
        }

        var scopedResults = db.AcademicResults.AsNoTracking().Where(result =>
            students.Any(student => student.Id == result.StudentId));
        var filtered = scopedResults;
        if (!string.IsNullOrEmpty(search))
        {
            filtered = filtered.Where(result => result.Student.Code.Contains(search) || result.Student.FullName.Contains(search));
        }

        if (!string.IsNullOrEmpty(term))
        {
            filtered = filtered.Where(result => result.Term == term);
        }

        var total = await filtered.CountAsync(cancellationToken);
        var pageCount = Math.Max(1, (int)Math.Ceiling((double)total / PageSize));
        var page = Math.Clamp(pageNumber, 1, pageCount);
        var results = await Project(filtered.OrderByDescending(result => result.Term)
                .ThenBy(result => result.Student.Code).ThenBy(result => result.Id)
                .Skip((page - 1) * PageSize).Take(PageSize))
            .ToListAsync(cancellationToken);
        var terms = await scopedResults.Select(result => result.Term).Distinct().OrderByDescending(value => value)
            .ToListAsync(cancellationToken);

        return View(new AcademicResultsListViewModel(search, term, studentId, studentLabel, page, pageCount, total,
            results.Select(Assess).ToList(), terms.Select(value => new SelectListItem(value, value)).ToList()));
    }

    [HttpGet]
    public async Task<IActionResult> Details([FromRoute] int id, CancellationToken cancellationToken)
    {
        if (!User.TryGetAccountId(out var accountId))
        {
            return Forbid();
        }

        var students = db.StudentProfiles.AsNoTracking().VisibleTo(User, accountId);
        var result = await Project(db.AcademicResults.AsNoTracking().Where(result => result.Id == id
                && students.Any(student => student.Id == result.StudentId)))
            .SingleOrDefaultAsync(cancellationToken);

        if (result is null)
        {
            return NotFound();
        }

        var assessed = Assess(result);
        return View(new AcademicResultDetailsViewModel(assessed, recommendations.Recommend(assessed.Risk.Assessment)));
    }

    [HttpGet]
    [Authorize(Roles = nameof(AccountRole.Admin))]
    public async Task<IActionResult> Create(int? studentId, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid || (studentId is int id
            && !await db.StudentProfiles.AnyAsync(student => student.Id == id, cancellationToken)))
        {
            return NotFound();
        }

        return View(await BuildFormAsync(new AcademicResultInputViewModel { StudentId = studentId }, null, cancellationToken));
    }

    [HttpPost]
    [Authorize(Roles = nameof(AccountRole.Admin))]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Create([FromForm, Bind(Prefix = InputPrefix)] AcademicResultInputViewModel input,
        CancellationToken cancellationToken) =>
        SaveAsync(input, null, cancellationToken);

    [HttpGet]
    [Authorize(Roles = nameof(AccountRole.Admin))]
    public async Task<IActionResult> Edit([FromRoute] int id, CancellationToken cancellationToken)
    {
        var result = await db.AcademicResults.AsNoTracking().SingleOrDefaultAsync(result => result.Id == id, cancellationToken);
        if (result is null)
        {
            return NotFound();
        }

        var input = new AcademicResultInputViewModel
        {
            StudentId = result.StudentId,
            Term = result.Term,
            Gpa = AcademicResultViewModel.FormatGpa(result.Gpa),
            CumulativeGpa = AcademicResultViewModel.FormatGpa(result.CumulativeGpa),
            Exception = result.CreditException,
            ExceptionReason = result.CreditExceptionReason,
            RegisteredCredits = result.RegisteredCredits,
            FailedCredits = result.FailedCredits
        };
        return View(await BuildFormAsync(input, id, cancellationToken));
    }

    [HttpPost]
    [Authorize(Roles = nameof(AccountRole.Admin))]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int id,
        [FromForm, Bind(Prefix = InputPrefix)] AcademicResultInputViewModel input, CancellationToken cancellationToken)
    {
        var result = await db.AcademicResults.SingleOrDefaultAsync(result => result.Id == id, cancellationToken);
        return result is null ? NotFound() : await SaveAsync(input, result, cancellationToken);
    }

    private async Task<IActionResult> SaveAsync(AcademicResultInputViewModel input, AcademicResult? result,
        CancellationToken cancellationToken)
    {
        var resultId = result?.Id;
        var viewName = result is null ? nameof(Create) : nameof(Edit);
        var acknowledgedUnderload = false;
        if (!User.TryGetAccountId(out var accountId)) return Forbid();
        if (ModelState.IsValid) await ValidateAssociationAsync(input, resultId, cancellationToken);
        if (ModelState.IsValid)
        {
            var student = await db.StudentProfiles.AsNoTracking().SingleAsync(s => s.Id == input.StudentId, cancellationToken);
            var policies = await db.CreditPolicies.AsNoTracking().ToListAsync(cancellationToken);
            var policy = CreditValidation.SelectPolicy(policies, student.Program, student.AdmissionCohort);
            var issue = CreditValidation.Check(policy, input.RegisteredCredits, input.Exception, input.Confirmed, input.ExceptionReason);
            if (issue is not null)
                ModelState.AddModelError($"{InputPrefix}.{nameof(input.RegisteredCredits)}", issue);
            acknowledgedUnderload = policy is not null && input.RegisteredCredits < policy.Minimum
                && input.Exception == CreditException.None;
        }

        if (!ModelState.IsValid)
        {
            return View(viewName, await BuildFormAsync(input, resultId, cancellationToken));
        }

        var term = input.Term.Trim();
        if (result is null)
        {
            result = new AcademicResult { Term = term };
            db.AcademicResults.Add(result);
        }
        else
        {
            result.Term = term;
        }

        result.StudentId = input.StudentId.GetValueOrDefault();
        result.Gpa = input.ParseGpa();
        result.CumulativeGpa = input.ParseCumulativeGpa();
        result.CreditException = input.Exception;
        result.CreditExceptionReason = input.Exception == CreditException.None ? null : input.ExceptionReason?.Trim();
        result.CreditConfirmedById = input.Exception == CreditException.None ? null : accountId;
        result.CreditConfirmedAtUtc = input.Exception == CreditException.None ? null : DateTimeOffset.UtcNow;
        result.RegisteredCredits = input.RegisteredCredits;
        result.FailedCredits = input.FailedCredits;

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
            await ValidateAssociationAsync(input, resultId, cancellationToken);
            if (ModelState.IsValid)
            {
                ModelState.AddModelError(string.Empty, "Dữ liệu vừa thay đổi. Kiểm tra thông tin và thử lại.");
            }

            return View(viewName, await BuildFormAsync(input, resultId, cancellationToken));
        }

        TempData["Success"] = "Đã lưu kết quả học tập.";
        if (acknowledgedUnderload)
            TempData["AcademicWarning"] = "Số tín chỉ đăng ký dưới mức tối thiểu của chương trình.";
        return RedirectToAction(nameof(Details), new { id = result.Id });
    }

    private async Task ValidateAssociationAsync(AcademicResultInputViewModel input, int? resultId,
        CancellationToken cancellationToken)
    {
        var studentId = input.StudentId.GetValueOrDefault();
        if (!await db.StudentProfiles.AnyAsync(student => student.Id == studentId, cancellationToken))
        {
            ModelState.AddModelError($"{InputPrefix}.{nameof(input.StudentId)}", "Sinh viên đã chọn không tồn tại.");
            return;
        }

        var term = input.Term.Trim();
        if (await db.AcademicResults.AnyAsync(result => result.StudentId == studentId && result.Term == term
            && (resultId == null || result.Id != resultId), cancellationToken))
        {
            ModelState.AddModelError($"{InputPrefix}.{nameof(input.Term)}", "Sinh viên đã có kết quả cho học kỳ này.");
        }
    }

    private async Task<AcademicResultFormViewModel> BuildFormAsync(AcademicResultInputViewModel input, int? resultId,
        CancellationToken cancellationToken)
    {
        var students = await db.StudentProfiles.OrderBy(student => student.Code).ThenBy(student => student.Id)
            .Select(student => new { student.Id, student.Code, student.FullName }).ToListAsync(cancellationToken);
        return new AcademicResultFormViewModel(resultId, input, students.Select(student =>
            new SelectListItem($"{student.Code} · {student.FullName}", student.Id.ToString(CultureInfo.InvariantCulture))).ToList());
    }

    private static IQueryable<AcademicResultViewModel> Project(IQueryable<AcademicResult> query) =>
        query.Select(result => new AcademicResultViewModel(result.Id, result.StudentId, result.Student.Code,
            result.Student.FullName, result.Term, result.Gpa, result.RegisteredCredits, result.FailedCredits));

    private AssessedAcademicResultViewModel Assess(AcademicResultViewModel result) =>
        new(result, new RiskAssessmentViewModel(riskService.Assess(result.Gpa, result.RegisteredCredits, result.FailedCredits)));
}
