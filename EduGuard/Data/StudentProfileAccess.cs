using System.Globalization;
using System.Security.Claims;
using EduGuard.Models;

namespace EduGuard.Data;

internal static class StudentProfileAccess
{
    public static bool TryGetAccountId(this ClaimsPrincipal user, out int accountId) =>
        int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), NumberStyles.None,
            CultureInfo.InvariantCulture, out accountId) && accountId > 0;

    public static IQueryable<StudentProfile> VisibleTo(
        this IQueryable<StudentProfile> profiles, ClaimsPrincipal user, int accountId)
    {
        if (user.IsInRole(nameof(AccountRole.Admin)))
        {
            return profiles;
        }

        if (user.IsInRole(nameof(AccountRole.Advisor)))
        {
            return profiles.Where(student => student.AdvisorId == accountId);
        }

        return user.IsInRole(nameof(AccountRole.Student))
            ? profiles.Where(student => student.AccountId == accountId)
            : profiles.Where(_ => false);
    }
}
