using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Moq;
using NUnit.Framework;
using Store.Mvc.Controllers;
using Store.Mvc.Localization;
using Store.Mvc.Models;

namespace Store.Mvc.Tests;

[TestFixture]
public class HomeControllerTests
{
    private FakeTimeProvider _timeProvider = null!;
    private DefaultHttpContext _httpContext = null!;
    private HomeController _controller = null!;

    [SetUp]
    public void SetUp()
    {
        _timeProvider = new FakeTimeProvider(new DateTimeOffset(2026, 11, 26, 12, 0, 0, TimeSpan.Zero));
        _httpContext = new DefaultHttpContext();
        var url = new Mock<IUrlHelper>();
        url.Setup(u => u.IsLocalUrl(It.IsAny<string?>())).Returns((string? value) => value != null && value.StartsWith('/'));

        _controller = new HomeController(NullLogger<HomeController>.Instance, _timeProvider)
        {
            ControllerContext = new ControllerContext { HttpContext = _httpContext },
            Url = url.Object
        };
    }

    [TearDown]
    public void TearDown()
    {
        _controller.Dispose();
    }

    [TestCase(404, true)]
    [TestCase(400, false)]
    public void StatusCode_ReturnsModelWithCode(int code, bool isNotFound)
    {
        var model = (StatusCodeViewModel)((ViewResult)_controller.StatusCode(code)).Model!;

        Assert.That(model.StatusCode, Is.EqualTo(code));
        Assert.That(model.IsNotFound, Is.EqualTo(isNotFound));
    }

    [Test]
    public void SetLanguage_SupportedCulture_WritesCultureCookieAndRedirectsBack()
    {
        //Act
        var result = _controller.SetLanguage(AppCultures.English, "/Products?search=lego");

        //Assert
        Assert.That(((LocalRedirectResult)result).Url, Is.EqualTo("/Products?search=lego"));

        var setCookie = _httpContext.Response.Headers.SetCookie.ToString();
        Assert.That(setCookie, Does.StartWith(CookieRequestCultureProvider.DefaultCookieName + "="));
        Assert.That(setCookie, Does.Contain("c%3Den-US%7Cuic%3Den-US"));
        Assert.That(setCookie, Does.Contain("expires=Fri, 26 Nov 2027"));
    }

    [Test]
    public void SetLanguage_UnsupportedCulture_ReturnsBadRequestWithoutCookie()
    {
        var result = _controller.SetLanguage("de-DE", "/Products");

        Assert.That(result, Is.InstanceOf<BadRequestResult>());
        Assert.That(_httpContext.Response.Headers.SetCookie.Count, Is.Zero);
    }

    [TestCase("https://evil.example/")]
    [TestCase(null)]
    public void SetLanguage_ForeignOrMissingReturnUrl_RedirectsHome(string? returnUrl)
    {
        var result = _controller.SetLanguage(AppCultures.English, returnUrl);

        Assert.That(((RedirectToActionResult)result).ActionName, Is.EqualTo(nameof(HomeController.Index)));
    }
}
