using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SocialNetwork.Admin.Services;

namespace SocialNetwork.Admin.Controllers;

[Authorize]
public sealed class HomeController(AdminApiClient api) : Controller
{
    public IActionResult Index()
    {
        var token = User.FindFirst("api_access_token")?.Value;
        if (string.IsNullOrWhiteSpace(token)) return RedirectToAction("Login", "Account");
        api.SetToken(token);
        return View();
    }
}
