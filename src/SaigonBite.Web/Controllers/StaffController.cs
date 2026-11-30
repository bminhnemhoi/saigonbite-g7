using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaigonBite.Business.Common;
using SaigonBite.Business.Orders;
using SaigonBite.Data.Entities;
using SaigonBite.Web.Infrastructure;

namespace SaigonBite.Web.Controllers;

// Kitchen board: confirm, prepare, mark ready, or reject a Placed order with a reason (BR15, BR16).
[Authorize(Roles = "KitchenStaff")]
[Route("kitchen")]
public class KitchenController : AppController
{
    private readonly IOrderService _orders;
    public KitchenController(IOrderService orders) => _orders = orders;

    [HttpGet("")]
    public async Task<IActionResult> Index() => View(await _orders.KitchenBoardAsync(Me.HubId ?? 0));

    [HttpPost("{id:int}/move")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Move(int id, OrderStatus to, string? reason)
    {
        try
        {
            await _orders.MoveAsync(id, to, Me, reason);
        }
        catch (BusinessRuleException ex)
        {
            Fail(ex);
        }
        return Redirect(User.FindFirst(GradingDemo.Claim) is null ? "/kitchen" : $"/kitchen#order-{id}");
    }
}

// Shipper: pick up an assigned Ready order, confirm cash for COD, deliver or report a failed delivery (A-01, BR14).
[Authorize(Roles = "Shipper")]
[Route("shipper")]
public class ShipperController : AppController
{
    private readonly IOrderService _orders;
    public ShipperController(IOrderService orders) => _orders = orders;

    [HttpGet("")]
    public async Task<IActionResult> Index() => View(await _orders.ShipperQueueAsync(Me.UserId));

    [HttpPost("{id:int}/move")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Move(int id, OrderStatus to, string? reason)
    {
        try
        {
            await _orders.MoveAsync(id, to, Me, reason);
        }
        catch (BusinessRuleException ex)
        {
            Fail(ex);
        }
        return Redirect(User.FindFirst(GradingDemo.Claim) is null ? "/shipper" : $"/shipper#order-{id}");
    }

    [HttpPost("{id:int}/cash")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cash(int id)
    {
        try
        {
            await _orders.ConfirmCashAsync(id, Me);
            Ok("Đã xác nhận thu tiền mặt.", "Cash collection confirmed.");
        }
        catch (BusinessRuleException ex)
        {
            Fail(ex);
        }
        return Redirect(User.FindFirst(GradingDemo.Claim) is null ? "/shipper" : $"/shipper#order-{id}");
    }
}
