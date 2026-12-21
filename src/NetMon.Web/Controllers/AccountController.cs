using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NetMon.Core.Dtos;
using NetMon.Web.Models;
using NetMon.Web.Services;

namespace NetMon.Web.Controllers;

[AllowAnonymous]
public class AccountController(ApiClient api) : Controller
{
    [HttpGet]
    public IActionResult Login(string? returnUrl = null) =>
        User.Identity?.IsAuthenticated == true ? RedirectToAction("Index", "Home") : View(new LoginViewModel { ReturnUrl = returnUrl });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(model);

        var result = await api.PostAsync<LoginResponseDto>("api/v1/auth/login",
            new LoginRequestDto { Username = model.Username, Password = model.Password }, ct);
        if (!result.Success || result.Data is null)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "Giriş başarısız.");
            return View(model);
        }

        var login = result.Data;
        var identity = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.Name, login.Username),
            new Claim(ClaimTypes.Role, login.Role.ToString())
        ], CookieAuthenticationDefaults.AuthenticationScheme);

        var properties = new AuthenticationProperties { IsPersistent = false, ExpiresUtc = login.ExpiresAt };
        // JWT, kimlik doğrulama çerezinin içinde (şifreli) saklanır
        properties.StoreTokens([new AuthenticationToken { Name = "access_token", Value = login.Token }]);

        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity), properties);

        return !string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl)
            ? LocalRedirect(model.ReturnUrl)
            : RedirectToAction("Index", "Home");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    public async Task<IActionResult> SessionExpired()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        TempData["Error"] = "Oturumunuzun süresi doldu, lütfen yeniden giriş yapın.";
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    public IActionResult AccessDenied() => View();
}
