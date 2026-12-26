using EduGuard.Data;
using EduGuard.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace EduGuard.Tests;

public sealed class ConfirmedTermTests
{
    [Fact]
    public async Task DefaultUsesLatestConfirmedCompleteTermInScope()
    {
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite("Data Source=:memory:").Options);
        await db.Database.OpenConnectionAsync();
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE StudentProfiles (Id INTEGER PRIMARY KEY);
            CREATE TABLE AcademicResults (StudentId INTEGER, Term TEXT, Gpa TEXT, RegisteredCredits INTEGER, FailedCredits INTEGER);
            CREATE TABLE ConfirmedAcademicTerms (Term TEXT PRIMARY KEY);
            INSERT INTO StudentProfiles VALUES(1),(2);
            INSERT INTO ConfirmedAcademicTerms VALUES('2024-2025-HK1'),('2024-2025-HK2');
            INSERT INTO AcademicResults VALUES
              (1,'2024-2025-HK1','0.0',10,1),(2,'2024-2025-HK1','2.5',10,0),
              (1,'2024-2025-HK2','2.5',10,0),(2,'2024-2025-HK2',NULL,10,0),
              (1,'2025-2026-HK1','2.5',78,0),(2,'2025-2026-HK1','2.5',10,0);
            """);
        Assert.Equal("2024-2025-HK1", await DashboardService.DefaultTermAsync(db, db.StudentProfiles, default));
        Assert.Equal("2024-2025-HK2", await DashboardService.DefaultTermAsync(db, db.StudentProfiles.Where(p => p.Id == 1), default));
        Assert.Null(await DashboardService.DefaultTermAsync(db, db.StudentProfiles.Where(p => p.Id == 99), default));
        await db.Database.ExecuteSqlRawAsync("DELETE FROM ConfirmedAcademicTerms");
        Assert.Null(await DashboardService.DefaultTermAsync(db, db.StudentProfiles, default));
    }
}
