using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using SocialNetwork.Admin.Services;

namespace SocialNetwork.Admin.Controllers;

public sealed class AccountController(AdminApiClient api) : Controller
{
    [HttpGet]
    public IActionResult Login() => User.Identity?.IsAuthenticated == true ? RedirectToAction("Index", "Home") : View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string email, string password, CancellationToken ct)
    {
        var result = await api.LoginAsync(email, password, ct);
        if (!result.Success) { ModelState.AddModelError(string.Empty, result.Error!); return View(); }
        var token = result.AccessToken!;
        api.SetToken(token);
        var claims = new List<Claim> { new(ClaimTypes.Name, email), new("api_access_token", token) };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity), new AuthenticationProperties { IsPersistent = false, AllowRefresh = false });
        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        var token = User.FindFirst("api_access_token")?.Value;
        if (!string.IsNullOrWhiteSpace(token)) api.SetToken(token);
        await api.LogoutApiAsync(ct);
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }
}
