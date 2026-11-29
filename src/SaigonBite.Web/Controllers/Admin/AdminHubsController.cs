using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaigonBite.Business.Catalog;
using SaigonBite.Business.Common;
using SaigonBite.Business.Hubs;

namespace SaigonBite.Web.Controllers.Admin;

// UC2 Manage Hubs & Capacity (owner 524H0169): Create, Read (live load), Update, Delete = deactivate (A-07).
[Authorize(Roles = "Admin")]
[Route("admin/hubs")]
public class AdminHubsController : AppController
{
    private readonly IHubService _hubs;
    private readonly ICatalogService _catalog;

    public AdminHubsController(IHubService hubs, ICatalogService catalog)
    {
        _hubs = hubs;
        _catalog = catalog;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index() => View("~/Views/Admin/Hubs/Index.cshtml", await _hubs.ListAsync());

    [HttpGet("new")]
    public async Task<IActionResult> New()
    {
        await LoadLookupsAsync();
        return View("~/Views/Admin/Hubs/Form.cshtml", new HubInput { Capacity = 20 });
    }

    [HttpPost("new")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(HubInput input)
    {
        try
        {
            var id = await _hubs.CreateAsync(input);
            Ok("Đã tạo bếp mới. Khách trong vùng 8 km có thể đặt món ngay.", "Hub created. Customers within 8 km can order from it now.");
            return Redirect($"/admin/hubs/{id}");
        }
        catch (BusinessRuleException ex)
        {
            Fail(ex);
            await LoadLookupsAsync();
            return View("~/Views/Admin/Hubs/Form.cshtml", input);
        }
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        var hub = await _hubs.GetAsync(id);
        await LoadLookupsAsync(id);
        return View("~/Views/Admin/Hubs/Form.cshtml", new HubInput
        {
            Code = hub.Code, Name = hub.Name, District = hub.District, Address = hub.Address, Capacity = hub.Capacity,
            BrandIds = hub.HubBrands.Select(b => b.BrandId).ToList(),
            DistancesKm = hub.Distances.ToDictionary(d => d.DeliveryAreaId, d => (decimal?)d.DistanceKm)
        });
    }

    [HttpPost("{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int id, HubInput input)
    {
        try
        {
            await _hubs.UpdateAsync(id, input);
            Ok("Đã lưu. Tải và luật giảm giá dùng sức chứa mới ngay lập tức.", "Saved. Load and discount rules use the new capacity immediately.");
            return Redirect($"/admin/hubs/{id}");
        }
        catch (BusinessRuleException ex)
        {
            Fail(ex);
            await LoadLookupsAsync(id);
            return View("~/Views/Admin/Hubs/Form.cshtml", input);
        }
    }

    [HttpPost("{id:int}/deactivate")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Deactivate(int id)
    {
        try
        {
            await _hubs.DeactivateAsync(id);
            Ok("Đã tắt bếp. Bếp vẫn còn trong lịch sử đơn và báo cáo hiệu suất.", "Hub deactivated. It stays in order history and utilization reports.");
        }
        catch (BusinessRuleException ex)
        {
            Fail(ex);
        }
        return Redirect($"/admin/hubs/{id}");
    }

    [HttpPost("{id:int}/reactivate")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reactivate(int id)
    {
        await _hubs.ReactivateAsync(id);
        Ok("Bếp đã nhận đơn trở lại.", "Hub is taking orders again.");
        return Redirect($"/admin/hubs/{id}");
    }

    private async Task LoadLookupsAsync(int? hubId = null)
    {
        ViewBag.HubId = hubId;
        ViewBag.Brands = await _catalog.BrandsWithItemsAsync();
        ViewBag.Areas = await _catalog.AreasAsync();
        if (hubId is not null)
        {
            var rows = await _hubs.ListAsync();
            ViewBag.Row = rows.Single(r => r.Hub.Id == hubId);
        }
    }
}
