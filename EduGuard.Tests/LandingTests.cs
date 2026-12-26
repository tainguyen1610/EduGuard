using EduGuard.Controllers;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace EduGuard.Tests;

public sealed class LandingTests
{
    [Fact]
    public void HomeReturnsTheLandingViewForAnonymousVisitors()
    {
        Assert.IsType<ViewResult>(new HomeController().Index());
    }
}
