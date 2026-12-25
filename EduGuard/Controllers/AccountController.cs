using System.Globalization;
using System.Security.Claims;
using System.Security.Cryptography;
using EduGuard.Data;
using EduGuard.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduGuard.Controllers;

[Authorize]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class AccountController(AppDbContext db, IPasswordHasher<Account> passwordHasher) : Controller
{
    private const string Scheme = CookieAuthenticationDefaults.AuthenticationScheme;
    private static readonly Account MissingAccount = CreateMissingAccount();

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction(nameof(DashboardController.Index), "Dashboard");
        }

        return View(new LoginViewModel { ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : null });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, CancellationToken cancellationToken)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction(nameof(DashboardController.Index), "Dashboard");
        }

        if (!Url.IsLocalUrl(model.ReturnUrl))
        {
            model.ReturnUrl = null;
            ModelState.Remove(nameof(LoginViewModel.ReturnUrl));
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var userName = model.UserName.Trim();
        var account = await db.Accounts.AsNoTracking()
            .SingleOrDefaultAsync(candidate => candidate.UserName == userName, cancellationToken);
        var candidate = account ?? MissingAccount;

        if (!VerifyPassword(candidate, model.Password) || account is null
            || account.Role is not (AccountRole.Admin or AccountRole.Advisor or AccountRole.Student))
        {
            ModelState.AddModelError(string.Empty, "Tên đăng nhập hoặc mật khẩu không đúng.");
            return View(model);
        }

        var identity = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, account.Id.ToString(CultureInfo.InvariantCulture)),
            new Claim(ClaimTypes.Name, account.UserName),
            new Claim(ClaimTypes.Role, account.Role.ToString())
        ], Scheme);

        await HttpContext.SignInAsync(Scheme, new ClaimsPrincipal(identity));

        return model.ReturnUrl is { } localUrl
            ? LocalRedirect(localUrl)
            : RedirectToAction(nameof(DashboardController.Index), "Dashboard");
    }

    [HttpGet]
    public IActionResult AccessDenied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        // Set a local destination before the cookie handler processes the sign-out.
        await HttpContext.SignOutAsync(Scheme, new AuthenticationProperties
        {
            RedirectUri = Url.Action(nameof(Login), "Account")
        });
        return RedirectToAction(nameof(Login));
    }

    private bool VerifyPassword(Account account, string password)
    {
        try
        {
            return passwordHasher.VerifyHashedPassword(account, account.PasswordHash, password)
                != PasswordVerificationResult.Failed;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static Account CreateMissingAccount()
    {
        // Do comparable password hashing work when the username is unknown.
        var account = new Account
        {
            UserName = string.Empty,
            DisplayName = string.Empty,
            PasswordHash = string.Empty,
            Role = AccountRole.Student
        };
        account.PasswordHash = new PasswordHasher<Account>()
            .HashPassword(account, Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));
        return account;
    }
}
