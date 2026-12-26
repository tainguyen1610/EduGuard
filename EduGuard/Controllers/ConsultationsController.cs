using EduGuard.Data;
using EduGuard.Models;
using EduGuard.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduGuard.Controllers;

[Authorize(Roles = nameof(AccountRole.Advisor) + "," + nameof(AccountRole.Student))]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class ConsultationsController(ConsultationService consultations) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        if (!User.TryGetAccountId(out var accountId)) return Forbid();
        if (User.IsInRole(nameof(AccountRole.Student)))
            return View("Student", await consultations.GetStudentConsultationsAsync(accountId, ct));

        return View(await consultations.GetRosterAsync(accountId, ct));
    }

    [HttpGet, Authorize(Roles = nameof(AccountRole.Advisor))]
    public async Task<IActionResult> History([FromRoute] int id, CancellationToken ct)
    {
        if (!User.TryGetAccountId(out var advisorId)) return Forbid();
        var history = await consultations.GetHistoryAsync(advisorId, id, ct);
        return history is null ? NotFound() : View(history);
    }

    [HttpGet, Authorize(Roles = nameof(AccountRole.Advisor))]
    public async Task<IActionResult> Create([FromRoute] int id, CancellationToken ct)
    {
        if (!User.TryGetAccountId(out var advisorId)) return Forbid();
        var student = await consultations.GetAssignedStudentAsync(advisorId, id, ct);
        return student is null ? NotFound() : View(new ConsultationCreateViewModel(student,
            new ConsultationCreateInput { Status = ConsultationStatuses.Pending }));
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = nameof(AccountRole.Advisor))]
    public async Task<IActionResult> Create([FromRoute] int id,
        [FromForm, Bind(Prefix = "Input")] ConsultationCreateInput input, CancellationToken ct)
    {
        if (!User.TryGetAccountId(out var advisorId)) return Forbid();
        if (!ModelState.IsValid)
        {
            var student = await consultations.GetAssignedStudentAsync(advisorId, id, ct);
            return student is null ? NotFound() : View(new ConsultationCreateViewModel(student, input));
        }

        if (!await consultations.CreateAsync(advisorId, id, input, ct)) return NotFound();
        TempData["Success"] = "Đã ghi nhận tư vấn.";
        return RedirectToAction(nameof(History), new { id });
    }

    [HttpGet, Authorize(Roles = nameof(AccountRole.Advisor))]
    public async Task<IActionResult> EditStatus([FromRoute] int id, CancellationToken ct)
    {
        if (!User.TryGetAccountId(out var advisorId)) return Forbid();
        var model = await consultations.GetEditAsync(advisorId, id, ct);
        return model is null ? NotFound() : View(model);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = nameof(AccountRole.Advisor))]
    public async Task<IActionResult> EditStatus([FromRoute] int id,
        [FromForm, Bind(Prefix = "Input")] ConsultationStatusInput input, CancellationToken ct)
    {
        if (!User.TryGetAccountId(out var advisorId)) return Forbid();
        var model = await consultations.GetEditAsync(advisorId, id, ct);
        if (model is null) return NotFound();
        if (!ModelState.IsValid) return View(model with { Input = input });

        if (!await consultations.UpdateStatusAsync(advisorId, id, input.Status!, ct)) return NotFound();
        TempData["Success"] = "Đã cập nhật trạng thái tư vấn.";
        return RedirectToAction(nameof(History), new { id = model.StudentId });
    }
}
