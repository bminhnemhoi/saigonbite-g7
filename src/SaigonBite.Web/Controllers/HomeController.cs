using Microsoft.AspNetCore.Mvc;
using SaigonBite.Business.Hubs;
using SaigonBite.Data.Entities;
using SaigonBite.Web.Infrastructure;

namespace SaigonBite.Web.Controllers;

public class HomeController : AppController
{
    private readonly IHubLoadService _load;
    private readonly AreaSelection _area;

    public HomeController(IHubLoadService load, AreaSelection area)
    {
        _load = load;
        _area = area;
    }

    [HttpGet("/")]
    public async Task<IActionResult> Index()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            var role = Me.Role;
            if (role == UserRole.Admin) return Redirect("/admin");
            if (role == UserRole.KitchenStaff) return Redirect("/kitchen");
            if (role == UserRole.Shipper) return Redirect("/shipper");
        }
        return View(await _load.HubsForAreaAsync(await _area.CurrentIdAsync()));
    }

    // EN / VI toggle (NFR3).
    [HttpGet("/lang/{code}")]
    public IActionResult SetLanguage(string code, string? back)
    {
        Response.Cookies.Append(Lang.Cookie, code == "en" ? "en" : "vi",
            new CookieOptions { IsEssential = true, Expires = DateTimeOffset.UtcNow.AddYears(1) });
        return LocalRedirect(string.IsNullOrEmpty(back) || !Url.IsLocalUrl(back) ? "/" : back);
    }

    [HttpPost("/area")]
    [ValidateAntiForgeryToken]
    public IActionResult SetArea(int areaId, string? back)
    {
        _area.Set(areaId);
        return LocalRedirect(string.IsNullOrEmpty(back) || !Url.IsLocalUrl(back) ? "/hubs" : back);
    }

    [HttpGet("/error/{code:int?}")]
    public IActionResult Error(int? code)
    {
        Response.StatusCode = code ?? 500;
        return View("~/Views/Error/Status.cshtml");
    }
}
