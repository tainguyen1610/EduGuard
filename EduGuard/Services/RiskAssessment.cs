namespace EduGuard.Services;

public enum RiskLevel
{
    Low,
    Medium,
    High,
    InsufficientData
}

public enum RiskReason
{
    MissingGpa,
    GpaOutOfRange,
    MissingRegisteredCredits,
    NegativeRegisteredCredits,
    ZeroRegisteredCredits,
    MissingFailedCredits,
    NegativeFailedCredits,
    FailedCreditsExceedRegisteredCredits,
    HighGpaRisk,
    MediumGpaRisk,
    LowGpaRisk,
    HighFailedCreditRisk,
    MediumFailedCreditRisk,
    LowFailedCreditRisk
}

public sealed record RiskAssessment(RiskLevel Level, decimal? FailedCreditRatio, IReadOnlyList<RiskReason> Reasons);
