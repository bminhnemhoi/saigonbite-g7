using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaigonBite.Business.Common;
using SaigonBite.Business.Hubs;
using SaigonBite.Business.Orders;
using SaigonBite.Data.Entities;
using SaigonBite.Web.Infrastructure;

namespace SaigonBite.Web.Controllers.Admin;

// Orders and shipper assignment (supporting use case F, A-01). The admin may also cancel a Confirmed order (BR16).
[Authorize(Roles = "Admin")]
[Route("admin/orders")]
public class AdminOrdersController : AppController
{
    private readonly IOrderService _orders;
    private readonly IHubService _hubs;

    public AdminOrdersController(IOrderService orders, IHubService hubs)
    {
        _orders = orders;
        _hubs = hubs;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(OrderStatus? status, int? hubId)
    {
        ViewBag.Status = status;
        ViewBag.HubId = hubId;
        ViewBag.Hubs = (await _hubs.ListAsync()).Select(r => r.Hub).ToList();
        ViewBag.Shippers = await _orders.AvailableShippersAsync();
        return View("~/Views/Admin/Orders/Index.cshtml", await _orders.AdminListAsync(status, hubId));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Details(int id) => View("~/Views/Admin/Orders/Details.cshtml", await _orders.GetAsync(id, Me));

    [HttpPost("{id:int}/assign")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Assign(int id, int shipperId)
    {
        try
        {
            await _orders.AssignShipperAsync(id, shipperId, Me);
            Ok("Đã phân công shipper.", "Shipper assigned.");
        }
        catch (BusinessRuleException ex)
        {
            Fail(ex);
        }
        if (User.HasClaim(claim => claim.Type == GradingDemo.Claim) && HttpContext.Session.GetInt32(GradingDemo.FocusKey) == id)
            return Redirect($"/admin/orders?status=Ready#order-{id}");
        return BackOr("/admin/orders?status=Ready");
    }

    [HttpPost("{id:int}/cancel")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id, string? reason)
    {
        try
        {
            await _orders.CancelAsync(id, Me, string.IsNullOrWhiteSpace(reason) ? "Cancelled by admin" : reason);
            Ok("Đã hủy đơn.", "Order cancelled.");
        }
        catch (BusinessRuleException ex)
        {
            Fail(ex);
        }
        return Redirect($"/admin/orders/{id}");
    }
}
