using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaigonBite.Business.Catalog;
using SaigonBite.Business.Hubs;
using SaigonBite.Web.Infrastructure;

namespace SaigonBite.Web.Controllers;

// Customer side of UC2: active hubs near the delivery address with their live load band (BR2, BR7, BR8).
[Authorize(Roles = "Customer")]
public class HubsController : AppController
{
    private readonly IHubLoadService _load;
    private readonly ICatalogService _catalog;
    private readonly AreaSelection _area;
    private readonly CartStore _cart;

    public HubsController(IHubLoadService load, ICatalogService catalog, AreaSelection area, CartStore cart)
    {
        _load = load;
        _catalog = catalog;
        _area = area;
        _cart = cart;
    }

    [HttpGet("/hubs")]
    public async Task<IActionResult> Index()
    {
        var areaId = await _area.CurrentIdAsync();
        ViewBag.Area = (await _catalog.AreasAsync()).Single(a => a.Id == areaId);
        ViewBag.CartHubId = _cart.Get().HubId;
        return View(await _load.HubsForAreaAsync(areaId));
    }

    [HttpGet("/hubs/{id:int}/menu")]
    public async Task<IActionResult> Menu(int id)
    {
        var areaId = await _area.CurrentIdAsync();
        var option = (await _load.HubsForAreaAsync(areaId)).FirstOrDefault(o => o.Hub.Id == id);
        if (option is null)
        {
            TempData["err"] = L["BR2 · Bếp này không giao tới địa chỉ bạn chọn.", "BR2 · This hub does not deliver to your address."];
            return Redirect("/hubs");
        }
        ViewBag.Option = option;
        ViewBag.Cart = _cart.Get();
        return View(await _catalog.MenuForHubAsync(id));
    }
}
