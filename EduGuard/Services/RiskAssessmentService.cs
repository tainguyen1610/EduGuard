namespace EduGuard.Services;

public sealed class RiskAssessmentService
{
    public RiskAssessment Assess(decimal? gpa, int? registeredCredits, int? failedCredits)
    {
        var issues = new List<RiskReason>();

        if (gpa is null)
        {
            issues.Add(RiskReason.MissingGpa);
        }
        else if (gpa is < 0m or > 4m)
        {
            issues.Add(RiskReason.GpaOutOfRange);
        }

        switch (registeredCredits)
        {
            case null:
                issues.Add(RiskReason.MissingRegisteredCredits);
                break;
            case < 0:
                issues.Add(RiskReason.NegativeRegisteredCredits);
                break;
            case 0:
                issues.Add(RiskReason.ZeroRegisteredCredits);
                break;
        }

        if (failedCredits is null)
        {
            issues.Add(RiskReason.MissingFailedCredits);
        }
        else if (failedCredits < 0)
        {
            issues.Add(RiskReason.NegativeFailedCredits);
        }
        else if (registeredCredits is >= 0 && failedCredits > registeredCredits)
        {
            issues.Add(RiskReason.FailedCreditsExceedRegisteredCredits);
        }

        // Valid credit counts can still yield a ratio when GPA is missing or invalid.
        decimal? ratio = registeredCredits is int registered && registered > 0
            && failedCredits is int failed && failed >= 0 && failed <= registered
            ? (decimal)failed / registered
            : null;

        if (issues.Count > 0 || gpa is not decimal score || ratio is not decimal rate)
        {
            return new RiskAssessment(RiskLevel.InsufficientData, ratio, issues.ToArray());
        }

        var (gpaLevel, gpaReason) = score switch
        {
            < 2m => (RiskLevel.High, RiskReason.HighGpaRisk),
            < 2.5m => (RiskLevel.Medium, RiskReason.MediumGpaRisk),
            _ => (RiskLevel.Low, RiskReason.LowGpaRisk)
        };
        var (creditLevel, creditReason) = rate switch
        {
            > 0.20m => (RiskLevel.High, RiskReason.HighFailedCreditRisk),
            >= 0.10m => (RiskLevel.Medium, RiskReason.MediumFailedCreditRisk),
            _ => (RiskLevel.Low, RiskReason.LowFailedCreditRisk)
        };

        if (gpaLevel == creditLevel)
        {
            return new RiskAssessment(gpaLevel, rate, [gpaReason, creditReason]);
        }

        return gpaLevel > creditLevel
            ? new RiskAssessment(gpaLevel, rate, [gpaReason])
            : new RiskAssessment(creditLevel, rate, [creditReason]);
    }
}
