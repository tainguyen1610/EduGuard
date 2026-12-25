using System.Security.Claims;
using EduGuard.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduGuard.Controllers;

[Authorize]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class DashboardController : Controller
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
    public IActionResult Admin() => View("Index", AccountRole.Admin);

    [HttpGet]
    [Authorize(Roles = nameof(AccountRole.Advisor))]
    public IActionResult Advisor() => View("Index", AccountRole.Advisor);

    [HttpGet]
    [Authorize(Roles = nameof(AccountRole.Student))]
    public IActionResult Student() => View("Index", AccountRole.Student);
}
