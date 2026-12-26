using System.ComponentModel.DataAnnotations;
using EduGuard.Controllers;
using EduGuard.Models;
using EduGuard.Services;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace EduGuard.Tests;

public sealed class SelfAssessmentTests
{
    private readonly SelfAssessmentController controller = new(new RiskAssessmentService(), new RecommendationService());

    [Fact]
    public void FirstVisitHasNoReportOrPrefilledValues()
    {
        var page = Page(controller.Index());
        Assert.Null(page.Report);
        Assert.Null(page.Input.Gpa);
        Assert.Null(page.Input.RegisteredCredits);
        Assert.Null(page.Input.FailedCredits);
    }

    [Theory]
    [InlineData("2,5", "10", "0", RiskLevel.Low, "0%")]
    [InlineData("2.00", "10", "1", RiskLevel.Medium, "10%")]
    [InlineData("4", "10", "2", RiskLevel.Medium, "20%")]
    [InlineData("2.49999999", "10", "0", RiskLevel.Medium, "0%")]
    [InlineData("3", "10000", "2001", RiskLevel.High, "20,01%")]
    [InlineData("0", "12", "0", RiskLevel.High, "0%")]
    [InlineData(null, "10", "3", RiskLevel.InsufficientData, "30%")]
    [InlineData(null, null, null, RiskLevel.InsufficientData, null)]
    [InlineData("3", "0", "0", RiskLevel.InsufficientData, null)]
    [InlineData("3", "10", "11", RiskLevel.InsufficientData, null)]
    [InlineData("3", "-1", "0", RiskLevel.InsufficientData, null)]
    [InlineData("3", "12", "-1", RiskLevel.InsufficientData, null)]
    [InlineData("-0,01", "10", "2", RiskLevel.InsufficientData, "20%")]
    [InlineData("4.01", "10", "2", RiskLevel.InsufficientData, "20%")]
    public void BuildsReportUsingTermFigures(string? gpa, string? registered, string? failed, RiskLevel level, string? ratio)
    {
        var input = new SelfAssessmentInput { Gpa = gpa, RegisteredCredits = registered, FailedCredits = failed };
        var report = Assert.IsType<SelfAssessmentReport>(Page(controller.Index(input)).Report);
        Assert.Equal(level, report.Risk.Assessment.Level);
        Assert.Equal(ratio, report.Risk.RatioText);
        Assert.NotEmpty(report.Risk.Assessment.Reasons);
        Assert.NotEmpty(report.Recommendation.Actions);
        Assert.Equal(new RecommendationService().Recommend(report.Risk.Assessment).Summary, report.Recommendation.Summary);
    }

    [Fact]
    public void PublicAssessmentUsesOnlyReasonsAtTheDecidingLevel()
    {
        var input = new SelfAssessmentInput
        {
            Terms = [new AssessmentTerm { Gpa = "2,40", RegisteredCredits = "7", FailedCredits = "3" }]
        };

        var report = Assert.IsType<SelfAssessmentReport>(Page(controller.Index(input)).Report);
        Assert.Equal(RiskLevel.High, report.Risk.Assessment.Level);
        Assert.Equal(RiskReason.HighFailedCreditRisk, Assert.Single(report.Risk.Assessment.Reasons));
        Assert.Contains("ưu tiên học lại", Assert.Single(report.Recommendation.Actions));
    }

    [Theory]
    [InlineData("2.3,4", "12", "0", nameof(SelfAssessmentInput.Gpa))]
    [InlineData("NaN", "12", "0", nameof(SelfAssessmentInput.Gpa))]
    [InlineData("11111111111111111111111111111", "12", "0", nameof(SelfAssessmentInput.Gpa))]
    [InlineData("3", "1.5", "0", nameof(SelfAssessmentInput.RegisteredCredits))]
    [InlineData("3", "10", "2147483648", nameof(SelfAssessmentInput.FailedCredits))]
    public void MalformedNumberProvidesFieldErrorAndNoReport(string gpa, string registered, string failed, string field)
    {
        var input = new SelfAssessmentInput { Gpa = gpa, RegisteredCredits = registered, FailedCredits = failed };
        var errors = new List<ValidationResult>();
        Assert.False(Validator.TryValidateObject(input, new ValidationContext(input), errors, true));
        var error = Assert.Single(errors);
        Assert.Contains(field, error.MemberNames);
        controller.ModelState.AddModelError("Input." + field, error.ErrorMessage!);
        var page = Page(controller.Index(input));
        Assert.Same(input, page.Input);
        Assert.Null(page.Report);
    }

    private static SelfAssessmentViewModel Page(IActionResult result) =>
        Assert.IsType<SelfAssessmentViewModel>(Assert.IsType<ViewResult>(result).Model);
}
