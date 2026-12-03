using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Time.Testing;
using NUnit.Framework;
using Store.Mvc.Security;

namespace Store.Mvc.Tests;

[TestFixture]
public class CookieUserSessionTests
{
    private DefaultHttpContext _httpContext = null!;
    private CookieUserSession _session = null!;

    [SetUp]
    public void SetUp()
    {
        _httpContext = new DefaultHttpContext();
        _session = new CookieUserSession(new HttpContextAccessor { HttpContext = _httpContext }, new FakeTimeProvider());
    }

    private void SetUser(string role, string? authenticationType)
    {
        // HttpContext.User після того, як UseAuthentication розшифрував cookie
        _httpContext.User = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, "7"),
            new Claim(ClaimTypes.Name, "user"),
            new Claim(ClaimTypes.Role, role)
        ], authenticationType));
    }

    [TestCase(AppRoles.ProductManager, true)]
    [TestCase(AppRoles.Seller, false)]
    public void CurrentUser_Claims_ReturnsUserFromClaims(string role, bool isProductManager)
    {
        SetUser(role, "Cookies");

        var user = _session.CurrentUser;

        Assert.That(user!.UserId, Is.EqualTo(7));
        Assert.That(user.Login, Is.EqualTo("user"));
        Assert.That(user.RoleName, Is.EqualTo(role));
        Assert.That(_session.IsAuthenticated, Is.True);
        Assert.That(_session.IsProductManager, Is.EqualTo(isProductManager));
    }

    [Test]
    public void CurrentUser_Anonymous_ReturnsNull()
    {
        Assert.That(_session.CurrentUser, Is.Null);
        Assert.That(_session.IsProductManager, Is.False);
    }

    [Test]
    public void CurrentUser_IdentityWithoutAuthenticationType_ReturnsNull()
    {
        SetUser(AppRoles.ProductManager, authenticationType: null);

        Assert.That(_session.CurrentUser, Is.Null);
        Assert.That(_session.IsProductManager, Is.False);
    }
}
