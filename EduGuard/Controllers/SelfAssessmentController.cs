using EduGuard.Models;
using EduGuard.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduGuard.Controllers;

[AllowAnonymous]
[Route("tu-danh-gia")]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class SelfAssessmentController(RiskAssessmentService risks, RecommendationService recommendations) : Controller
{
    [HttpGet]
    public IActionResult Index() => View(new SelfAssessmentViewModel(new SelfAssessmentInput { Terms = [new()] }));

    [HttpPost, ValidateAntiForgeryToken, RequestFormLimits(ValueCountLimit = 200, ValueLengthLimit = 2048)]
    public IActionResult Index([FromForm, Bind(Prefix = nameof(SelfAssessmentViewModel.Input))] SelfAssessmentInput input)
    {
        if (!ModelState.IsValid)
            return View(new SelfAssessmentViewModel(input));

        var latest = input.Terms.LastOrDefault() ?? (AssessmentTerm)input;
        var gpa = latest.GpaValue;
        var registered = latest.RegisteredValue;
        var failed = latest.FailedValue;
        var risk = risks.Assess(gpa, registered, failed);
        var report = new SelfAssessmentReport(gpa, registered, failed,
            new RiskAssessmentViewModel(risk), recommendations.Recommend(risk));
        return View(new SelfAssessmentViewModel(input, report));
    }
}
