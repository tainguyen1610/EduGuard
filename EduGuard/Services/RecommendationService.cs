namespace EduGuard.Services;

public sealed record StudyRecommendation(string Summary, IReadOnlyList<string> Actions);

public sealed class RecommendationService
{
    public StudyRecommendation Recommend(RiskAssessment assessment) => assessment.Level switch
    {
        RiskLevel.Low => new("Duy trì kết quả học tập hiện tại.",
            ["Tiếp tục theo dõi GPA và tiến độ tích lũy tín chỉ sau mỗi học kỳ."]),
        RiskLevel.Medium => new("Điều chỉnh kế hoạch học tập cho học kỳ tới.",
            ImprovementActions(assessment.Reasons)),
        RiskLevel.High => new("Liên hệ cố vấn học tập để trao đổi về kế hoạch hỗ trợ.",
            ImprovementActions(assessment.Reasons)),
        RiskLevel.InsufficientData => new("Bổ sung hoặc kiểm tra thông tin học tập của học kỳ.",
            DataReviewActions(assessment.Reasons)),
        _ => throw new ArgumentOutOfRangeException(nameof(assessment), assessment.Level, "Unknown academic risk level.")
    };

    private static IReadOnlyList<string> ImprovementActions(IReadOnlyList<RiskReason> reasons)
    {
        var actions = new List<string>();
        if (reasons.Any(reason => reason is RiskReason.MediumGpaRisk or RiskReason.HighGpaRisk))
        {
            actions.Add("Để cải thiện GPA, dành thời gian ôn tập hằng tuần cho các học phần có điểm thấp và trao đổi với giảng viên khi cần.");
        }

        if (reasons.Contains(RiskReason.HighFailedCreditRisk))
        {
            actions.Add("Để giảm tỷ lệ tín chỉ trượt, ưu tiên học lại các học phần chưa đạt và trao đổi với cố vấn về thứ tự đăng ký.");
        }
        else if (reasons.Contains(RiskReason.MediumFailedCreditRisk))
        {
            actions.Add("Để giảm tỷ lệ tín chỉ trượt, cân đối số tín chỉ đăng ký với thời gian học và sắp xếp các học phần cần học lại.");
        }

        return actions;
    }

    private static IReadOnlyList<string> DataReviewActions(IReadOnlyList<RiskReason> reasons)
    {
        var actions = new List<string>();
        if (reasons.Any(reason => reason is RiskReason.MissingGpa or RiskReason.GpaOutOfRange))
        {
            actions.Add("Bổ sung hoặc đối chiếu GPA của học kỳ trên thang điểm 4.");
        }

        if (reasons.Any(reason => reason is RiskReason.MissingRegisteredCredits or RiskReason.NegativeRegisteredCredits
            or RiskReason.MissingFailedCredits or RiskReason.NegativeFailedCredits or RiskReason.FailedCreditsExceedRegisteredCredits))
        {
            actions.Add("Bổ sung hoặc đối chiếu số tín chỉ đăng ký và số tín chỉ trượt của học kỳ.");
        }

        if (reasons.Contains(RiskReason.ZeroRegisteredCredits))
        {
            actions.Add("Nếu không đăng ký tín chỉ trong kỳ này, hãy xem lại đề xuất ở kỳ có đăng ký.");
        }

        return actions;
    }
}
