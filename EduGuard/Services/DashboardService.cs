using System.Security.Claims;
using EduGuard.Data;
using EduGuard.Models;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace EduGuard.Services;

public sealed class DashboardService(AppDbContext db, RiskAssessmentService risks, RecommendationService recommendations)
{
    private static readonly RiskLevel[] Levels = [RiskLevel.High, RiskLevel.Medium, RiskLevel.InsufficientData, RiskLevel.Low];

    public async Task<CohortDashboardViewModel> GetCohortAsync(ClaimsPrincipal user, int accountId,
        string? term, RiskLevel? risk, CancellationToken cancellationToken)
    {
        var profiles = db.StudentProfiles.AsNoTracking().VisibleTo(user, accountId);
        var results = db.AcademicResults.AsNoTracking();
        var terms = await results.Where(result => profiles.Any(student => student.Id == result.StudentId))
            .Select(result => result.Term).Distinct().OrderByDescending(value => value)
            .ToListAsync(cancellationToken);
        var selectedTerm = term ?? await DefaultTermAsync(db, profiles, cancellationToken);

        // The existing unique (StudentId, Term) index limits the join to one row per profile.
        var rows = await profiles.LeftJoin(results.Where(result => result.Term == selectedTerm),
                student => student.Id, result => result.StudentId,
                (student, result) => new
                {
                    student.Id,
                    student.Code,
                    student.FullName,
                    ResultId = result == null ? (int?)null : result.Id,
                    Gpa = result == null ? null : result.Gpa,
                    Registered = result == null ? null : result.RegisteredCredits,
                    Failed = result == null ? null : result.FailedCredits
                })
            .OrderBy(row => row.Code).ThenBy(row => row.Id)
            .ToListAsync(cancellationToken);
        var assessed = rows.Select(row => new DashboardAttentionItem(new DashboardStudent(row.Id, row.Code, row.FullName),
            row.ResultId, Assess(row.Gpa, row.Registered, row.Failed))).ToList();

        var counts = assessed.ToLookup(item => item.Risk.Assessment.Level);
        var attention = Levels.Where(level => risk is RiskLevel filter ? level == filter : level != RiskLevel.Low)
            .SelectMany(level => counts[level]).ToList();
        var distribution = new List<DashboardRiskBand>(Levels.Length);
        var runningTotal = 0;
        foreach (var level in Levels)
        {
            var count = counts[level].Count();
            var start = Percent(runningTotal, rows.Count);
            runningTotal += count;
            distribution.Add(new DashboardRiskBand(level, count, Percent(count, rows.Count), start,
                Percent(runningTotal, rows.Count)));
        }

        return new CohortDashboardViewModel(selectedTerm, risk, rows.Count,
            TermOptions(terms, selectedTerm), distribution, attention);
    }

    public async Task<StudentDashboardViewModel> GetPersonalAsync(ClaimsPrincipal user, int accountId,
        string? term, CancellationToken cancellationToken)
    {
        var student = await db.StudentProfiles.AsNoTracking().VisibleTo(user, accountId)
            .Where(profile => profile.AccountId == accountId)
            .Select(profile => new DashboardStudent(profile.Id, profile.Code, profile.FullName))
            .SingleOrDefaultAsync(cancellationToken);
        if (student is null)
        {
            return new StudentDashboardViewModel(null, null, [], null, [], Assess(null, null, null), null);
        }

        term ??= await DefaultTermAsync(db, db.StudentProfiles.AsNoTracking().Where(p => p.Id == student.Id), cancellationToken);
        var rows = await db.AcademicResults.AsNoTracking().Where(result => result.StudentId == student.Id)
            .OrderBy(result => result.Term).ThenBy(result => result.Id)
            .Select(result => new
            {
                Result = new DashboardTermResult(result.Id, result.Term, result.Gpa,
                    result.RegisteredCredits, result.FailedCredits),
                Selected = result.Term == term
            })
            .ToListAsync(cancellationToken);
        var current = rows.SingleOrDefault(row => row.Selected)?.Result;
        var selectedTerm = current?.Term ?? term;
        var terms = rows.AsEnumerable().Reverse().Select(row => row.Result.Term);
        var risk = Assess(current?.Gpa, current?.RegisteredCredits, current?.FailedCredits);

        return new StudentDashboardViewModel(student, selectedTerm, TermOptions(terms, selectedTerm), current,
            rows.Select(row => row.Result).ToList(), risk, recommendations.Recommend(risk.Assessment));
    }

    public static async Task<string?> DefaultTermAsync(AppDbContext context, IQueryable<StudentProfile> scope, CancellationToken ct)
    {
        if (!await scope.AnyAsync(ct)) return null;
        var valid = context.AcademicResults.AsNoTracking().Where(r => r.Gpa >= 0m && r.Gpa <= 4m
            && r.RegisteredCredits > 0 && r.FailedCredits >= 0 && r.FailedCredits <= r.RegisteredCredits);
        return await context.ConfirmedAcademicTerms.AsNoTracking()
            .Where(t => !scope.Any(s => !valid.Any(r => r.StudentId == s.Id && r.Term == t.Term)))
            .OrderByDescending(t => t.Term).Select(t => t.Term).FirstOrDefaultAsync(ct);
    }

    private RiskAssessmentViewModel Assess(decimal? gpa, int? registered, int? failed) =>
        new(risks.Assess(gpa, registered, failed));

    private static decimal Percent(int count, int total) => total == 0 ? 0 : count * 100m / total;

    private static IReadOnlyList<SelectListItem> TermOptions(IEnumerable<string> terms, string? selected)
    {
        var options = terms.Select(term => new SelectListItem(term, term)).ToList();
        if (selected is not null && !options.Any(term => term.Value == selected))
        {
            options.Insert(0, new SelectListItem(selected, selected));
        }

        return options;
    }
}
