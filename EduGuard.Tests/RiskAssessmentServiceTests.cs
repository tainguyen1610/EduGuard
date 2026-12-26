using EduGuard.Models;
using EduGuard.Services;
using Xunit;

namespace EduGuard.Tests;

public sealed class RiskAssessmentServiceTests
{
    private readonly RiskAssessmentService service = new();

    public static TheoryData<decimal, RiskLevel, RiskReason> GpaBoundaries => new()
    {
        { 0m, RiskLevel.High, RiskReason.HighGpaRisk },
        { 1.99m, RiskLevel.High, RiskReason.HighGpaRisk },
        { 1.9999m, RiskLevel.High, RiskReason.HighGpaRisk },
        { 2m, RiskLevel.Medium, RiskReason.MediumGpaRisk },
        { 2.49m, RiskLevel.Medium, RiskReason.MediumGpaRisk },
        { 2.4999m, RiskLevel.Medium, RiskReason.MediumGpaRisk },
        { 2.5m, RiskLevel.Low, RiskReason.LowGpaRisk },
        { 4m, RiskLevel.Low, RiskReason.LowGpaRisk }
    };

    [Theory]
    [MemberData(nameof(GpaBoundaries))]
    public void ClassifiesGpaBoundaries(decimal gpa, RiskLevel level, RiskReason reason)
    {
        var assessment = service.Assess(gpa, registeredCredits: 10, failedCredits: 0);

        Assert.Equal(level, assessment.Level);
        Assert.Equal(0m, assessment.FailedCreditRatio);
        Assert.Equal(level == RiskLevel.Low ? [reason, RiskReason.LowFailedCreditRisk] : new[] { reason },
            assessment.Reasons);
    }

    public static TheoryData<int, int, RiskLevel, RiskReason> FailedCreditBoundaries => new()
    {
        { 10_000, 999, RiskLevel.Low, RiskReason.LowFailedCreditRisk },
        { 10_000, 1_000, RiskLevel.Medium, RiskReason.MediumFailedCreditRisk },
        { 10_000, 1_001, RiskLevel.Medium, RiskReason.MediumFailedCreditRisk },
        { 10_000, 1_999, RiskLevel.Medium, RiskReason.MediumFailedCreditRisk },
        { 10_000, 2_000, RiskLevel.Medium, RiskReason.MediumFailedCreditRisk },
        { 10_000, 2_001, RiskLevel.High, RiskReason.HighFailedCreditRisk },
        { 2_000_000_000, 199_999_999, RiskLevel.Low, RiskReason.LowFailedCreditRisk },
        { 2_000_000_000, 400_000_001, RiskLevel.High, RiskReason.HighFailedCreditRisk },
        { 3, 1, RiskLevel.High, RiskReason.HighFailedCreditRisk }
    };

    [Theory]
    [MemberData(nameof(FailedCreditBoundaries))]
    public void ClassifiesUnroundedFailedCreditRatio(int registered, int failed, RiskLevel level, RiskReason reason)
    {
        var assessment = service.Assess(3m, registered, failed);

        Assert.Equal(level, assessment.Level);
        Assert.Equal((decimal)failed / registered, assessment.FailedCreditRatio);
        Assert.Equal(level == RiskLevel.Low ? [RiskReason.LowGpaRisk, reason] : new[] { reason },
            assessment.Reasons);
    }

    public static TheoryData<decimal?, int?, int?, decimal?, RiskReason> InvalidInputs => new()
    {
        { null, 20, 4, 0.20m, RiskReason.MissingGpa },
        { 3m, null, 2, null, RiskReason.MissingRegisteredCredits },
        { 3m, 20, null, null, RiskReason.MissingFailedCredits },
        { 3m, 0, 0, null, RiskReason.ZeroRegisteredCredits },
        { -0.0001m, 20, 4, 0.20m, RiskReason.GpaOutOfRange },
        { 4.0001m, 20, 0, 0m, RiskReason.GpaOutOfRange },
        { 3m, -1, 0, null, RiskReason.NegativeRegisteredCredits },
        { 3m, 20, -1, null, RiskReason.NegativeFailedCredits },
        { 3m, 20, 21, null, RiskReason.FailedCreditsExceedRegisteredCredits }
    };

    [Theory]
    [MemberData(nameof(InvalidInputs))]
    public void InvalidOrMissingInputProducesInsufficientData(decimal? gpa, int? registered, int? failed,
        decimal? expectedRatio, RiskReason reason)
    {
        var assessment = service.Assess(gpa, registered, failed);

        Assert.Equal(RiskLevel.InsufficientData, assessment.Level);
        Assert.Equal(expectedRatio, assessment.FailedCreditRatio);
        Assert.Equal(reason, Assert.Single(assessment.Reasons));
    }

    [Fact]
    public void ReportsAllMissingInputsWithoutSubstitutingZero()
    {
        var assessment = service.Assess(null, null, null);

        Assert.Equal(RiskLevel.InsufficientData, assessment.Level);
        Assert.Null(assessment.FailedCreditRatio);
        Assert.Equal(new[] { RiskReason.MissingGpa, RiskReason.MissingRegisteredCredits, RiskReason.MissingFailedCredits },
            assessment.Reasons);
    }

    [Fact]
    public void MissingGpaOverridesHighCreditRiskButPreservesTheRatio()
    {
        var assessment = service.Assess(null, registeredCredits: 20, failedCredits: 5);

        Assert.Equal(RiskLevel.InsufficientData, assessment.Level);
        Assert.Equal(0.25m, assessment.FailedCreditRatio);
        Assert.Equal(RiskReason.MissingGpa, Assert.Single(assessment.Reasons));
    }

    public static TheoryData<decimal, int, RiskLevel, RiskReason> MismatchedCriteria => new()
    {
        { 1.9m, 0, RiskLevel.High, RiskReason.HighGpaRisk },
        { 3m, 21, RiskLevel.High, RiskReason.HighFailedCreditRisk },
        { 2.2m, 0, RiskLevel.Medium, RiskReason.MediumGpaRisk },
        { 3m, 10, RiskLevel.Medium, RiskReason.MediumFailedCreditRisk },
        { 1.9m, 20, RiskLevel.High, RiskReason.HighGpaRisk },
        { 2m, 21, RiskLevel.High, RiskReason.HighFailedCreditRisk }
    };

    [Theory]
    [MemberData(nameof(MismatchedCriteria))]
    public void UsesTheHigherRiskAndReturnsOnlyItsReason(decimal gpa, int failed, RiskLevel level, RiskReason reason)
    {
        var assessment = service.Assess(gpa, registeredCredits: 100, failed);

        Assert.Equal(level, assessment.Level);
        Assert.Equal(reason, Assert.Single(assessment.Reasons));
    }

    [Fact]
    public void ThreeFailedCreditsOutOfSevenDoesNotListTheGoodGpaAsAReason()
    {
        var assessment = service.Assess(3.07m, registeredCredits: 7, failedCredits: 3);

        Assert.Equal(RiskLevel.High, assessment.Level);
        Assert.Equal(RiskReason.HighFailedCreditRisk, Assert.Single(assessment.Reasons));
        Assert.Equal("42,86%", new RiskAssessmentViewModel(assessment).RatioText);
    }

    [Fact]
    public void ReportsMultipleIssuesWithoutListingAnOtherwiseValidRiskCriterion()
    {
        var assessment = service.Assess(null, registeredCredits: 0, failedCredits: 1);
        Assert.Equal(RiskLevel.InsufficientData, assessment.Level);
        Assert.Null(assessment.FailedCreditRatio);
        Assert.Equal([RiskReason.MissingGpa, RiskReason.ZeroRegisteredCredits,
            RiskReason.FailedCreditsExceedRegisteredCredits], assessment.Reasons);
    }

    [Fact]
    public void RecalculatesWhenTheSameAcademicResultIsEdited()
    {
        var result = new AcademicResult { Id = 1, StudentId = 1, Term = "HK1", Gpa = 1.9m,
            RegisteredCredits = 20, FailedCredits = 5 };
        var before = service.Assess(result.Gpa, result.RegisteredCredits, result.FailedCredits);

        result.Gpa = 2.5m;
        result.FailedCredits = 0;
        var after = service.Assess(result.Gpa, result.RegisteredCredits, result.FailedCredits);

        Assert.Equal(RiskLevel.High, before.Level);
        Assert.Equal(0.25m, before.FailedCreditRatio);
        Assert.Equal([RiskReason.HighGpaRisk, RiskReason.HighFailedCreditRisk], before.Reasons);
        Assert.Equal(RiskLevel.Low, after.Level);
        Assert.Equal(0m, after.FailedCreditRatio);
        Assert.Equal(new[] { RiskReason.LowGpaRisk, RiskReason.LowFailedCreditRisk }, after.Reasons);
    }
}
