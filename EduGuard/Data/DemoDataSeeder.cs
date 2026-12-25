using System.Data;
using System.Globalization;
using EduGuard.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EduGuard.Data;

internal static class DemoDataSeeder
{
    private const int StudentCount = 100;
    private const string DemoProgram = "Chương trình giả lập EduGuard";
    private static readonly string[] Terms =
        ["2024-2025-HK1", "2024-2025-HK2", "2025-2026-HK1", "2025-2026-HK2"];

    private static readonly (string UserName, string DisplayName, AccountRole Role)[] DemoAccounts =
    [
        ("demo.admin", "Quản trị viên demo", AccountRole.Admin),
        ("demo.advisor.01", "Cố vấn demo 01", AccountRole.Advisor),
        ("demo.advisor.02", "Cố vấn demo 02", AccountRole.Advisor),
        ("demo.student.01", "Sinh viên demo 001", AccountRole.Student),
        ("demo.student.02", "Sinh viên demo 002", AccountRole.Student)
    ];

    public static async Task SeedAsync(AppDbContext db, ILogger logger, CancellationToken cancellationToken)
    {
        // Read passwords exclusively from User Secrets before opening a database connection.
        var secrets = new ConfigurationBuilder()
            .AddUserSecrets<AppDbContext>(optional: true)
            .Build();
        var passwords = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var demo in DemoAccounts)
        {
            var key = $"DemoSeed:Passwords:{demo.UserName}";
            var password = secrets[key];
            if (string.IsNullOrWhiteSpace(password))
            {
                throw new InvalidOperationException($"Missing demo password in User Secrets: '{key}'.");
            }

            passwords.Add(demo.UserName, password);
        }

        await using var transaction = await db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);

        var userNames = DemoAccounts.Select(account => account.UserName).ToArray();
        var accounts = (await db.Accounts
            .Where(account => userNames.Contains(account.UserName))
            .ToListAsync(cancellationToken))
            .ToDictionary(account => account.UserName, StringComparer.OrdinalIgnoreCase);

        var addedAccounts = 0;
        var hasher = new PasswordHasher<Account>();
        foreach (var demo in DemoAccounts)
        {
            if (accounts.TryGetValue(demo.UserName, out var existingAccount))
            {
                if (existingAccount.Role != demo.Role || existingAccount.DisplayName != demo.DisplayName)
                {
                    throw new InvalidOperationException($"Conflicting demo account: '{demo.UserName}'.");
                }

                continue;
            }

            var account = new Account
            {
                UserName = demo.UserName,
                DisplayName = demo.DisplayName,
                Role = demo.Role,
                PasswordHash = string.Empty
            };
            account.PasswordHash = hasher.HashPassword(account, passwords[demo.UserName]);
            db.Accounts.Add(account);
            accounts.Add(account.UserName, account);
            addedAccounts++;
        }

        // Save generated account IDs inside the same transaction for profile matching.
        await db.SaveChangesAsync(cancellationToken);

        var codes = Enumerable.Range(1, StudentCount)
            .Select(number => $"DEMO-SV-{number.ToString("D3", CultureInfo.InvariantCulture)}")
            .ToArray();
        var existingProfiles = (await db.StudentProfiles
            .Where(student => codes.Contains(student.Code))
            .ToListAsync(cancellationToken))
            .ToDictionary(student => student.Code, StringComparer.OrdinalIgnoreCase);

        var advisors = new[] { accounts["demo.advisor.01"], accounts["demo.advisor.02"] };
        var studentAccounts = new[] { accounts["demo.student.01"], accounts["demo.student.02"] };
        var profiles = new StudentProfile[StudentCount];
        var addedProfiles = 0;
        for (var index = 0; index < StudentCount; index++)
        {
            var code = codes[index];
            var fullName = $"Sinh viên demo {(index + 1).ToString("D3", CultureInfo.InvariantCulture)}";
            var advisorId = advisors[index % advisors.Length].Id;
            int? accountId = index < studentAccounts.Length ? studentAccounts[index].Id : null;
            if (existingProfiles.TryGetValue(code, out var existingProfile))
            {
                if (existingProfile.FullName != fullName || existingProfile.Program != DemoProgram
                    || existingProfile.AdvisorId != advisorId || existingProfile.AccountId != accountId)
                {
                    throw new InvalidOperationException($"Conflicting demo student profile: '{code}'.");
                }

                profiles[index] = existingProfile;
                continue;
            }

            var profile = new StudentProfile
            {
                Code = code,
                FullName = fullName,
                Program = DemoProgram,
                AdvisorId = advisorId,
                AccountId = accountId
            };
            profiles[index] = profile;
            db.StudentProfiles.Add(profile);
            addedProfiles++;
        }

        await db.SaveChangesAsync(cancellationToken);

        var studentIds = profiles.Select(profile => profile.Id).ToArray();
        var existingResults = await db.AcademicResults
            .Where(result => studentIds.Contains(result.StudentId) && Terms.Contains(result.Term))
            .Select(result => new { result.StudentId, result.Term })
            .ToListAsync(cancellationToken);
        var existingTerms = existingResults.ToLookup(result => result.StudentId, result => result.Term);

        var addedResults = 0;
        for (var studentIndex = 0; studentIndex < profiles.Length; studentIndex++)
        {
            var studentId = profiles[studentIndex].Id;
            for (var termIndex = 0; termIndex < Terms.Length; termIndex++)
            {
                var term = Terms[termIndex];
                if (existingTerms[studentId].Contains(term, StringComparer.OrdinalIgnoreCase))
                {
                    continue;
                }

                db.AcademicResults.Add(CreateAcademicResult(studentId, studentIndex, term, termIndex));
                addedResults++;
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        logger.LogInformation("Demo seed added {Accounts} accounts, {Profiles} profiles and {Results} academic results.",
            addedAccounts, addedProfiles, addedResults);
    }

    private static AcademicResult CreateAcademicResult(int studentId, int studentIndex, string term, int termIndex)
    {
        // Rotate scenarios by term so the same student can show different outcomes over time.
        (decimal? Gpa, int? Registered, int? Failed) grades = ((studentIndex + termIndex * 11) % 20) switch
        {
            0 => (1.99m, 15, 0),
            1 => (2.00m, 15, 0),
            2 => (2.50m, 15, 0),
            3 => (3.20m, 11, 1),
            4 => (3.20m, 20, 2),
            5 => (3.20m, 15, 3),
            6 => (3.20m, 14, 3),
            7 => (2.25m, 15, 6),
            8 => (1.75m, 20, 2),
            9 => (null, 15, 3),
            10 => (3.10m, null, 2),
            11 => (3.10m, 15, null),
            12 => (3.10m, 0, 0),
            13 => (0m, 15, 15),
            14 => (4m, 18, 0),
            _ => (2.70m + ((studentIndex + termIndex) % 11) / 10m, 18, 0)
        };

        return new AcademicResult
        {
            StudentId = studentId,
            Term = term,
            Gpa = grades.Gpa,
            RegisteredCredits = grades.Registered,
            FailedCredits = grades.Failed
        };
    }
}
