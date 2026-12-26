using EduGuard.Models;
using EduGuard.Services;
using Xunit;

namespace EduGuard.Tests;

public sealed class RecommendationServiceTests
{
    private readonly RiskAssessmentService risks = new();
    private readonly RecommendationService recommendations = new();

    public static TheoryData<decimal, int, int, RiskLevel, bool, bool> ValidCases => new()
    {
        { 2.5m, 20, 0, RiskLevel.Low, false, false },
        { 2.2m, 20, 0, RiskLevel.Medium, true, false },
        { 3.2m, 20, 4, RiskLevel.Medium, false, true },
        { 2.2m, 20, 4, RiskLevel.Medium, true, true },
        { 1.9m, 20, 0, RiskLevel.High, true, false },
        { 3.2m, 20, 5, RiskLevel.High, false, true },
        { 1.9m, 20, 5, RiskLevel.High, true, true },
        { 1.9m, 20, 4, RiskLevel.High, true, false },
        { 2.2m, 20, 5, RiskLevel.High, false, true }
    };

    [Theory]
    [MemberData(nameof(ValidCases))]
    public void MatchesGuidanceToRiskAndAllContributingCauses(decimal gpa, int registered, int failed,
        RiskLevel level, bool gpaAdvice, bool failedCreditsAdvice)
    {
        var result = risks.Assess(gpa, registered, failed);
        var recommendation = recommendations.Recommend(result);

        Assert.Equal(level, result.Level);
        Assert.Equal(level switch
        {
            RiskLevel.Low => "Duy trì kết quả học tập hiện tại.",
            RiskLevel.Medium => "Điều chỉnh kế hoạch học tập cho học kỳ tới.",
            _ => "Liên hệ cố vấn học tập để trao đổi về kế hoạch hỗ trợ."
        }, recommendation.Summary);
        Assert.Equal(gpaAdvice, recommendation.Actions.Any(action => action.Contains("cải thiện GPA")));
        Assert.Equal(failedCreditsAdvice, recommendation.Actions.Any(action => action.Contains("giảm tỷ lệ tín chỉ trượt")));
        Assert.Equal(level == RiskLevel.Low ? 1 : (gpaAdvice ? 1 : 0) + (failedCreditsAdvice ? 1 : 0),
            recommendation.Actions.Count);
    }

    public static TheoryData<decimal?, int?, int?, bool, bool, bool> IncompleteCases => new()
    {
        { null, 20, 5, true, false, false },
        { null, null, null, true, true, false },
        { 4.1m, 20, 0, true, false, false },
        { 1.9m, 20, null, false, true, false },
        { 3m, 2, 3, false, true, false },
        { 3m, 0, 0, false, false, true },
        { 3m, 0, null, false, true, true }
    };

    [Theory]
    [MemberData(nameof(IncompleteCases))]
    public void AsksForDataReviewBeforeGivingRiskSpecificAdvice(decimal? gpa, int? registered, int? failed,
        bool reviewGpa, bool reviewCredits, bool zeroRegistered)
    {
        var result = risks.Assess(gpa, registered, failed);
        var recommendation = recommendations.Recommend(result);

        Assert.Equal(RiskLevel.InsufficientData, result.Level);
        Assert.Equal("Bổ sung hoặc kiểm tra thông tin học tập của học kỳ.", recommendation.Summary);
        Assert.Equal(reviewGpa, recommendation.Actions.Any(action => action.Contains("đối chiếu GPA")));
        Assert.Equal(reviewCredits, recommendation.Actions.Any(action => action.Contains("đối chiếu số tín chỉ")));
        Assert.Equal(zeroRegistered, recommendation.Actions.Any(action => action.Contains("không đăng ký tín chỉ")));
        Assert.DoesNotContain(recommendation.Actions, action =>
            action.Contains("cải thiện GPA") || action.Contains("giảm tỷ lệ tín chỉ trượt"));
    }

    [Fact]
    public void UsesNewAssessmentAfterTheSameResultIsEdited()
    {
        var result = new AcademicResult
        {
            StudentId = 1, Term = "HK1", Gpa = 1.8m, RegisteredCredits = 20, FailedCredits = 5
        };
        var before = recommendations.Recommend(risks.Assess(result.Gpa, result.RegisteredCredits, result.FailedCredits));

        result.Gpa = 3.1m;
        result.FailedCredits = 0;
        var after = recommendations.Recommend(risks.Assess(result.Gpa, result.RegisteredCredits, result.FailedCredits));

        Assert.StartsWith("Liên hệ cố vấn học tập", before.Summary);
        Assert.Collection(before.Actions,
            action => Assert.Contains("cải thiện GPA", action),
            action => Assert.Contains("giảm tỷ lệ tín chỉ trượt", action));
        Assert.StartsWith("Duy trì kết quả học tập", after.Summary);
        Assert.Single(after.Actions);
    }
}
