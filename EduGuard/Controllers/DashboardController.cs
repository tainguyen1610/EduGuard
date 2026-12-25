using System.Security.Claims;
using EduGuard.Data;
using EduGuard.Models;
using EduGuard.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduGuard.Controllers;

[Authorize]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class DashboardController(DashboardService dashboard) : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        var action = User.FindFirst(ClaimTypes.Role)?.Value switch
        {
            nameof(AccountRole.Admin) => nameof(Admin),
            nameof(AccountRole.Advisor) => nameof(Advisor),
            nameof(AccountRole.Student) => nameof(Student),
            _ => null
        };

        return action is null ? Forbid() : RedirectToAction(action);
    }

    [HttpGet]
    [Authorize(Roles = nameof(AccountRole.Admin))]
    public Task<IActionResult> Admin(string? term, RiskLevel? risk, CancellationToken cancellationToken) =>
        CohortAsync(term, risk, cancellationToken);

    [HttpGet]
    [Authorize(Roles = nameof(AccountRole.Advisor))]
    public Task<IActionResult> Advisor(string? term, RiskLevel? risk, CancellationToken cancellationToken) =>
        CohortAsync(term, risk, cancellationToken);

    [HttpGet]
    [Authorize(Roles = nameof(AccountRole.Student))]
    public async Task<IActionResult> Student(string? term, CancellationToken cancellationToken)
    {
        if (!User.TryGetAccountId(out var accountId))
        {
            return Forbid();
        }

        term = term?.Trim();
        if (!ModelState.IsValid || term?.Length > 32)
        {
            return BadRequest();
        }

        return View(await dashboard.GetPersonalAsync(User, accountId,
            string.IsNullOrEmpty(term) ? null : term, cancellationToken));
    }

    private async Task<IActionResult> CohortAsync(string? term, RiskLevel? risk, CancellationToken cancellationToken)
    {
        if (!User.TryGetAccountId(out var accountId))
        {
            return Forbid();
        }

        term = term?.Trim();
        if (!ModelState.IsValid || term?.Length > 32 || (risk is RiskLevel level && !Enum.IsDefined(level)))
        {
            return BadRequest();
        }

        return View("Cohort", await dashboard.GetCohortAsync(User, accountId,
            string.IsNullOrEmpty(term) ? null : term, risk, cancellationToken));
    }
}
