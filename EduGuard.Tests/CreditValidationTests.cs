using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using EduGuard.Controllers;
using EduGuard.Data;
using EduGuard.Models;
using EduGuard.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace EduGuard.Tests;

public sealed class CreditValidationTests
{
    [Theory]
    [InlineData(126,11,23)]
    [InlineData(123,11,23)]
    [InlineData(135,12,25)]
    [InlineData(125,11,23)]
    [InlineData(122,11,22)]
    [InlineData(124,11,23)]
    [InlineData(121,11,22)]
    public void CalculatesLimitsForEachProgram(int total, int min, int max)
    {
        var policy = Policy();
        policy.TotalCredits = total;
        Assert.Equal(min, policy.Minimum);
        Assert.Equal(max, policy.Maximum);
        Assert.Null(CreditValidation.Check(policy, min, CreditException.None, false, null));
        Assert.Null(CreditValidation.Check(policy, max, CreditException.None, false, null));
    }

    [Theory]
    [InlineData("0", true)]
    [InlineData("4", true)]
    [InlineData(null, true)]
    [InlineData("4,1", false)]
    [InlineData("-0.1", false)]
    public void ValidatesNullableCumulativeGpa(string? value, bool expected)
    {
        var model = new AcademicResultInputViewModel { StudentId = 1, Term = "HK1", CumulativeGpa = value };
        Assert.Equal(expected, Validator.TryValidateObject(model, new ValidationContext(model), [], true));
    }

    [Fact]
    public void AppliesCohortWithoutInferringIt()
    {
        var program = Policy();
        var cohort = Policy();
        cohort.Cohort = 2024;
        Assert.Same(program, CreditValidation.SelectPolicy([cohort,program], program.Program, null));
        Assert.Same(cohort, CreditValidation.SelectPolicy([program,cohort], program.Program, 2024));
    }

    [Fact]
    public void RequiresApprovedExceptionsAndDocumentedFinalTerm()
    {
        var policy = Policy();
        Assert.NotNull(CreditValidation.Check(policy, 10, CreditException.None, false, null));
        Assert.Null(CreditValidation.Check(policy, 10, CreditException.None, true, null));
        Assert.NotNull(CreditValidation.Check(policy, 10, CreditException.FinalTerm, true, " "));
        Assert.Null(CreditValidation.Check(policy, 10, CreditException.FinalTerm, true, "Kế hoạch đã xác nhận"));
        Assert.NotNull(CreditValidation.Check(policy, 24, CreditException.Overload, true, "Có lý do"));
        policy.IsVerified = true;
        policy.ApprovedOverloadLimit = 25;
        Assert.NotNull(CreditValidation.Check(policy, 24, CreditException.Overload, false, "Có lý do"));
        Assert.Null(CreditValidation.Check(policy, 25, CreditException.Overload, true, "Có lý do"));
        Assert.NotNull(CreditValidation.Check(policy, 26, CreditException.Overload, true, "Có lý do"));
    }

    [Fact]
    public async Task SqlitePersistsAdminConfirmationAndReportsExistingAnomaly()
    {
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite("Data Source=:memory:").Options);
        await db.Database.OpenConnectionAsync();
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE Accounts (Id INTEGER PRIMARY KEY);
            CREATE TABLE StudentProfiles (Id INTEGER PRIMARY KEY, Code TEXT, FullName TEXT, Program TEXT, AdmissionCohort INTEGER, AdvisorId INTEGER, AccountId INTEGER);
            CREATE TABLE CreditPolicies (Id INTEGER PRIMARY KEY, Program TEXT, Cohort INTEGER, TotalCredits INTEGER, MainSemesters INTEGER, IsVerified INTEGER, ApprovedOverloadLimit INTEGER, AllowsUnderloadException INTEGER, Source TEXT);
            CREATE TABLE AcademicResults (Id INTEGER PRIMARY KEY, StudentId INTEGER REFERENCES StudentProfiles(Id), Term TEXT,
                Gpa TEXT, CumulativeGpa TEXT, CreditException INTEGER NOT NULL DEFAULT 0, CreditExceptionReason TEXT,
                CreditConfirmedById INTEGER REFERENCES Accounts(Id), CreditConfirmedAtUtc TEXT, RegisteredCredits INTEGER, FailedCredits INTEGER, UNIQUE(StudentId,Term));
            INSERT INTO Accounts VALUES (8);
            INSERT INTO StudentProfiles VALUES (1,'FIXTURE','Sinh viên giả lập','Công nghệ thông tin',NULL,8,NULL);
            INSERT INTO CreditPolicies VALUES (1,'Công nghệ thông tin',0,126,8,1,26,0,'Quyết định thử nghiệm');
            INSERT INTO AcademicResults (Id,StudentId,Term,Gpa,RegisteredCredits,FailedCredits) VALUES (401,1,'Old',2.5,78,0);
            """);
        var http = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier,"8"),
                new Claim(ClaimTypes.Role,"Admin")], "Fixture"))
        };
        var controller = new AcademicResultsController(db, new(), new())
        {
            ControllerContext = new ControllerContext { HttpContext = http },
            TempData = new TempDataDictionary(http, new TestTempData())
        };
        var input = new AcademicResultInputViewModel { StudentId = 1, Term = "New", Gpa = "3", CumulativeGpa = "2.95",
            RegisteredCredits = 25, FailedCredits = 0, Exception = CreditException.Overload, ExceptionReason = "Có văn bản duyệt" };
        Assert.IsType<ViewResult>(await controller.Create(input, default));
        Assert.Equal(1, await db.AcademicResults.CountAsync());
        controller.ModelState.Clear();
        input.Confirmed = true;
        Assert.IsType<RedirectToActionResult>(await controller.Create(input, default));
        var saved = await db.AcademicResults.AsNoTracking().SingleAsync(r => r.Term == "New");
        Assert.Equal(8, saved.CreditConfirmedById);
        Assert.Equal(TimeSpan.Zero, saved.CreditConfirmedAtUtc!.Value.Offset);
        Assert.Equal(2.95m, saved.CumulativeGpa);
        Assert.Equal(input.ExceptionReason, saved.CreditExceptionReason);
        Assert.IsType<ViewResult>(await controller.Create(input, default));

        var audit = new CreditPoliciesController(db);
        var report = Assert.IsType<List<AcademicAnomaly>>(Assert.IsType<ViewResult>(await audit.Anomalies(default)).Model);
        Assert.Contains(report, row => row.ResultId == 401 && row.Description.Contains("78"));
        Assert.Contains(report, row => row.ResultId == null && row.Description.Contains("khóa tuyển sinh"));
        Assert.Equal(78, (await db.AcademicResults.SingleAsync(r => r.Id == 401)).RegisteredCredits);
        Assert.Equal("Admin", typeof(CreditPoliciesController).GetCustomAttributes(typeof(AuthorizeAttribute), true)
            .Cast<AuthorizeAttribute>().Single().Roles);
    }

    private static CreditPolicy Policy() => new() { Program = "Công nghệ thông tin", TotalCredits = 126, MainSemesters = 8 };

    private sealed class TestTempData : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }
}
