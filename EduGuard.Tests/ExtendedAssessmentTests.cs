using System.ComponentModel.DataAnnotations;
using EduGuard.Controllers;
using EduGuard.Models;
using EduGuard.Services;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace EduGuard.Tests;

public class ExtendedAssessmentTests
{
    [Theory]
    [InlineData("2,4999", RiskLevel.Medium)]
    [InlineData("2.50", RiskLevel.Low)]
    [InlineData(null, RiskLevel.InsufficientData)]
    public void OnlyLatestTermDeterminesRisk(string? latest, RiskLevel expected)
    {
        var input = new SelfAssessmentInput
        {
            Gpa = "0", Debt = 100, HighCourses = 10, Planned = 40, AdmissionScore = "1",
            Terms = [new() { Gpa = "1", RegisteredCredits = "10", FailedCredits = "8" },
                new() { Gpa = latest, RegisteredCredits = "10", FailedCredits = "0" }]
        };
        var controller = new SelfAssessmentController(new(), new());
        var page = Assert.IsType<SelfAssessmentViewModel>(Assert.IsType<ViewResult>(controller.Index(input)).Model);
        Assert.Equal(expected, page.Report!.Risk.Assessment.Level);
    }

    [Fact]
    public void SupplementalDataRejectsNegativeCountsAndInvalidScores()
    {
        static bool Valid(object model) => Validator.TryValidateObject(model, new ValidationContext(model), [], true);
        Assert.False(Valid(new SelfAssessmentInput { HighCourses = -1 }));
        Assert.False(Valid(new SelfAssessmentInput { AdmissionScore = "abc" }));
        Assert.False(Valid(new AssessmentTerm { CumulativeGpa = "4.01" }));
        Assert.True(Valid(new AssessmentTerm { CumulativeGpa = "0" }));
        Assert.False(Valid(new SelfAssessmentInput { Terms = Enumerable.Range(0, 33).Select(_ => new AssessmentTerm()).ToList() }));
        Assert.False(Valid(new SelfAssessmentInput { Terms = [new() { RegisteredCredits = "5", FailedCredits = "6" }, new()] }));
    }
}
