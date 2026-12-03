using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Store.Mvc.Interfaces;
using StoreDTO;

namespace Store.Mvc.Security;

public class CookieUserSession(IHttpContextAccessor httpContextAccessor, TimeProvider timeProvider) : IWebUserSession
{
    public static readonly TimeSpan RememberMeDuration = TimeSpan.FromDays(14);

    private HttpContext HttpContext => httpContextAccessor.HttpContext
        ?? throw new InvalidOperationException("CookieUserSession працює лише під час обробки HTTP-запиту.");

    public UserDTO? CurrentUser
    {
        get
        {
            var principal = HttpContext.User;
            var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
            if (principal.Identity?.IsAuthenticated != true || userId == null)
            {
                return null;
            }

            return new UserDTO
            {
                UserId = int.Parse(userId, CultureInfo.InvariantCulture),
                Login = principal.Identity.Name ?? string.Empty,
                RoleName = principal.FindFirstValue(ClaimTypes.Role) ?? string.Empty
            };
        }
    }

    public bool IsAuthenticated => CurrentUser != null;

    public bool IsProductManager => CurrentUser?.RoleName == AppRoles.ProductManager;

    public Task SignInAsync(UserDTO user, bool isPersistent)
    {
        List<Claim> claims =
        [
            new(ClaimTypes.NameIdentifier, user.UserId.ToString(CultureInfo.InvariantCulture)),
            new(ClaimTypes.Name, user.Login),
            new(ClaimTypes.Role, user.RoleName)
        ];

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var properties = new AuthenticationProperties { IsPersistent = isPersistent };
        if (isPersistent)
        {
            properties.ExpiresUtc = timeProvider.GetUtcNow().Add(RememberMeDuration);
        }

        return HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity), properties);
    }

    public Task SignOutAsync()
    {
        return HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    }
}
