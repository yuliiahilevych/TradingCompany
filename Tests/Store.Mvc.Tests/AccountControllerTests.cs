using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Moq;
using NUnit.Framework;
using Store.Mvc.Controllers;
using Store.Mvc.Interfaces;
using Store.Mvc.Models;
using Store.Mvc.Security;
using StoreBL.Exceptions;
using StoreBL.Users;
using StoreDTO;

namespace Store.Mvc.Tests;

[TestFixture]
public class AccountControllerTests
{
    private Mock<IAuthService> _authService = null!;
    private Mock<IWebUserSession> _userSession = null!;
    private Mock<IUrlHelper> _url = null!;
    private FakeLogger<AccountController> _logger = null!;
    private AccountController _controller = null!;

    [SetUp]
    public void SetUp()
    {
        _authService = new Mock<IAuthService>();
        _userSession = new Mock<IWebUserSession>();
        _logger = new FakeLogger<AccountController>();

        _url = new Mock<IUrlHelper>();
        _url.Setup(u => u.IsLocalUrl(It.IsAny<string?>())).Returns((string? url) => url != null && url.StartsWith('/'));

        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, "seller")], "Test"))
        };
        _controller = new AccountController(_authService.Object, _userSession.Object, _logger,
            new KeyStringLocalizer<AccountController>())
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext },
            TempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>()),
            Url = _url.Object
        };
    }

    [TearDown]
    public void TearDown()
    {
        _controller.Dispose();
    }

    private void SetupCorrectPassword()
    {
        _authService.Setup(s => s.ValidateCredentialsAsync("manager", "secret1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserDTO { UserId = 1, Login = "manager", RoleName = AppRoles.ProductManager });
    }

    [Test]
    public async Task Login_WrongPassword_ShowsGenericErrorLogsWarningAndDoesNotSignIn()
    {
        //Arrange
        _authService.Setup(s => s.ValidateCredentialsAsync("manager", "wrong", It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserDTO?)null);
        var model = new LoginViewModel { Login = "manager", Password = "wrong" };

        //Act
        var result = await _controller.Login(model, CancellationToken.None);

        //Assert
        Assert.That(((ViewResult)result).Model, Is.SameAs(model));
        Assert.That(_controller.ModelState[string.Empty]!.Errors[0].ErrorMessage, Is.EqualTo("Неправильний логін або пароль."));
        _userSession.Verify(s => s.SignInAsync(It.IsAny<UserDTO>(), It.IsAny<bool>()), Times.Never);

        Assert.That(_logger.LatestRecord.Level, Is.EqualTo(LogLevel.Warning));
        Assert.That(_logger.LatestRecord.Message, Does.Contain("manager"));
        Assert.That(_logger.LatestRecord.Message, Does.Not.Contain("wrong"), "Пароль не потрапляє в журнал");
    }

    [Test]
    public async Task Login_LocalReturnUrl_SignsInAndRedirectsBack()
    {
        SetupCorrectPassword();

        var result = await _controller.Login(
            new LoginViewModel { Login = "manager", Password = "secret1", RememberMe = true, ReturnUrl = "/Products" }, CancellationToken.None);

        Assert.That(((RedirectResult)result).Url, Is.EqualTo("/Products"));
        _userSession.Verify(s => s.SignInAsync(It.Is<UserDTO>(u => u.UserId == 1), true), Times.Once);
        Assert.That(_controller.TempData["StatusMessage"], Is.EqualTo("Вітаємо, manager!"));
    }

    [TestCase("https://evil.example/")]
    [TestCase(null)]
    public async Task Login_ForeignOrMissingReturnUrl_RedirectsHome(string? returnUrl)
    {
        SetupCorrectPassword();

        var result = await _controller.Login(
            new LoginViewModel { Login = "manager", Password = "secret1", ReturnUrl = returnUrl }, CancellationToken.None);

        var redirect = (RedirectToActionResult)result;
        Assert.That(redirect.ControllerName, Is.EqualTo("Home"));
        Assert.That(redirect.ActionName, Is.EqualTo(nameof(HomeController.Index)));
    }

    [Test]
    public async Task Register_Valid_CreatesSellerAndSignsIn()
    {
        _authService.Setup(s => s.CreateUserAsync("newbie", "secret1", AppRoles.Seller, It.IsAny<CancellationToken>())).ReturnsAsync(9);

        var result = await _controller.Register(
            new RegisterViewModel { Login = "newbie", Password = "secret1", ConfirmPassword = "secret1" }, CancellationToken.None);

        Assert.That(result, Is.InstanceOf<RedirectToActionResult>());
        _userSession.Verify(s => s.SignInAsync(
            It.Is<UserDTO>(u => u.UserId == 9 && u.RoleName == AppRoles.Seller), false), Times.Once);
        Assert.That(_logger.LatestRecord.Message, Does.Not.Contain("secret1"));
    }

    [Test]
    public async Task Register_DuplicateLogin_ShowsErrorAndDoesNotSignIn()
    {
        _authService.Setup(s => s.CreateUserAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new BusinessRuleException("Користувач \"newbie\" вже існує."));

        var result = await _controller.Register(new RegisterViewModel { Login = "newbie", Password = "secret1" }, CancellationToken.None);

        Assert.That(result, Is.InstanceOf<ViewResult>());
        Assert.That(_controller.ModelState.IsValid, Is.False);
        _userSession.Verify(s => s.SignInAsync(It.IsAny<UserDTO>(), It.IsAny<bool>()), Times.Never);
    }

    [Test]
    public async Task Logout_SignsOutAndShowsMessage()
    {
        var result = await _controller.Logout();

        Assert.That(result, Is.InstanceOf<RedirectToActionResult>());
        _userSession.Verify(s => s.SignOutAsync(), Times.Once);
        Assert.That(_controller.TempData["StatusMessage"], Is.EqualTo("Ви вийшли із застосунку."));
    }

    [Test]
    public async Task ChangePassword_TakesUserIdFromSession()
    {
        _userSession.Setup(s => s.CurrentUser).Returns(new UserDTO { UserId = 4 });
        _authService.Setup(s => s.ChangePasswordAsync(4, "old123", "new123", It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var result = await _controller.ChangePassword(
            new ChangePasswordViewModel { CurrentPassword = "old123", NewPassword = "new123" }, CancellationToken.None);

        Assert.That(((RedirectToActionResult)result).ActionName, Is.EqualTo(nameof(AccountController.Profile)));
    }

    [Test]
    public void AccessDenied_LogsWarningWithLoginAndUrl()
    {
        var result = _controller.AccessDenied("/Products");

        Assert.That(result, Is.InstanceOf<ViewResult>());
        var record = _logger.LatestRecord;
        Assert.That(record.Level, Is.EqualTo(LogLevel.Warning));
        Assert.That(record.GetStructuredStateValue("Login"), Is.EqualTo("seller"));
        Assert.That(record.GetStructuredStateValue("ReturnUrl"), Is.EqualTo("/Products"));
    }
}
