using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Store.Mvc.Interfaces;
using Store.Mvc.Models;
using Store.Mvc.Security;
using StoreBL.Exceptions;
using StoreBL.Users;
using StoreDTO;

namespace Store.Mvc.Controllers;

public class AccountController(
    IAuthService authService,
    IWebUserSession userSession,
    ILogger<AccountController> logger,
    IStringLocalizer<AccountController> localizer) : Controller
{
    public IActionResult Login(string? returnUrl)
    {
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await authService.ValidateCredentialsAsync(model.Login, model.Password, cancellationToken);
        if (user == null)
        {
            logger.LogWarning("Failed login attempt for {Login}", model.Login);

            ModelState.AddModelError(string.Empty, "Неправильний логін або пароль.");
            return View(model);
        }

        await userSession.SignInAsync(user, model.RememberMe);
        logger.LogInformation("User {Login} (id {UserId}) signed in", user.Login, user.UserId);
        TempData["StatusMessage"] = localizer["Вітаємо, {0}!", user.Login].Value;
        return RedirectToLocal(model.ReturnUrl);
    }

    public IActionResult Register()
    {
        return View(new RegisterViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model, CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            try
            {
                var userId = await authService.CreateUserAsync(model.Login, model.Password, AppRoles.Seller, cancellationToken);
                await userSession.SignInAsync(
                    new UserDTO { UserId = userId, Login = model.Login.Trim(), RoleName = AppRoles.Seller }, isPersistent: false);

                logger.LogInformation("User {Login} (id {UserId}) registered", model.Login.Trim(), userId);
                TempData["StatusMessage"] = localizer["Обліковий запис «{0}» створено. Ви увійшли.", model.Login.Trim()].Value;
                return RedirectToAction(nameof(HomeController.Index), "Home");
            }
            catch (BusinessRuleException ex)
            {
                AddErrors(ex);
            }
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await userSession.SignOutAsync();
        logger.LogInformation("User {Login} signed out", User.Identity?.Name);
        TempData["StatusMessage"] = localizer["Ви вийшли із застосунку."].Value;
        return RedirectToAction(nameof(HomeController.Index), "Home");
    }

    [Authorize]
    public async Task<IActionResult> Profile()
    {
        var result = await HttpContext.AuthenticateAsync();
        var model = new ProfileViewModel
        {
            Login = User.Identity?.Name ?? string.Empty,
            IsProductManager = userSession.IsProductManager,
            IsPersistent = result.Properties?.IsPersistent == true,
            IssuedUtc = result.Properties?.IssuedUtc,
            ExpiresUtc = result.Properties?.ExpiresUtc,
            Claims = User.Claims.Select(c => (c.Type, c.Value)).ToList()
        };
        return View(model);
    }

    [Authorize]
    public IActionResult ChangePassword()
    {
        return View(new ChangePasswordViewModel());
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model, CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            try
            {
                var userId = userSession.CurrentUser!.UserId;
                if (!await authService.ChangePasswordAsync(userId, model.CurrentPassword, model.NewPassword, cancellationToken))
                {
                    return NotFound();
                }

                logger.LogInformation("User {Login} (id {UserId}) changed password", User.Identity?.Name, userId);
                TempData["StatusMessage"] = localizer["Пароль змінено."].Value;
                return RedirectToAction(nameof(Profile));
            }
            catch (BusinessRuleException ex)
            {
                AddErrors(ex);
            }
        }

        return View(model);
    }

    public IActionResult AccessDenied(string? returnUrl)
    {
        logger.LogWarning("User {Login} without required role tried to open {ReturnUrl}", User.Identity?.Name, returnUrl);

        return View();
    }

    private IActionResult RedirectToLocal(string? returnUrl)
    {
        if (Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        return RedirectToAction(nameof(HomeController.Index), "Home");
    }

    private void AddErrors(BusinessRuleException ex)
    {
        foreach (var error in ex.Errors)
        {
            ModelState.AddModelError(string.Empty, error);
        }
    }
}
