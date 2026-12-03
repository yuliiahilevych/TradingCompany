using System.Diagnostics;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Store.Mvc.Localization;
using Store.Mvc.Models;

namespace Store.Mvc.Controllers;

public class HomeController(ILogger<HomeController> logger, TimeProvider timeProvider) : Controller
{
    public static readonly TimeSpan LanguageCookieDuration = TimeSpan.FromDays(365);

    public IActionResult Index()
    {
        return View();
    }

    public IActionResult About()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult SetLanguage(string culture, string? returnUrl)
    {
        if (!AppCultures.Supported.Contains(culture))
        {
            return BadRequest();
        }

        Response.Cookies.Append(
            CookieRequestCultureProvider.DefaultCookieName,
            CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(culture)),
            new CookieOptions { Expires = timeProvider.GetUtcNow().Add(LanguageCookieDuration), IsEssential = true });

        if (Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }

        return RedirectToAction(nameof(Index));
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public new IActionResult StatusCode(int code)
    {
        var feature = HttpContext.Features.Get<IStatusCodeReExecuteFeature>();
        logger.LogInformation("Status code {StatusCode} for {Path}", code, feature?.OriginalPath);

        return View(new StatusCodeViewModel { StatusCode = code, OriginalPath = feature?.OriginalPath });
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {

        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
