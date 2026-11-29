using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaigonBite.Business.Common;
using SaigonBite.Business.Orders;
using SaigonBite.Data.Entities;
using SaigonBite.Web.Infrastructure;

namespace SaigonBite.Web.Controllers;

// UC1 Read (track own orders), Update (edit while Placed) and Delete (cancel while Placed or Confirmed).
[Authorize(Roles = "Customer")]
[Route("orders")]
public class OrdersController : AppController
{
    private readonly IOrderService _orders;
    public OrdersController(IOrderService orders) => _orders = orders;

    [HttpGet("")]
    public async Task<IActionResult> Index() => View(await _orders.ListForCustomerAsync(User.UserId()));

    // FR27, FR35: another customer's order returns 403 (ForbiddenException -> ErrorFilter).
    [HttpGet("{id:int}")]
    public async Task<IActionResult> Details(int id) => View(await _orders.GetAsync(id, Me));

    [HttpGet("{id:int}/edit")]
    public async Task<IActionResult> Edit(int id)
    {
        var order = await _orders.GetAsync(id, Me);
        try
        {
            var lines = order.Lines.Select(l => new CartLineInput(l.MenuItemId, l.Quantity)).ToList();
            ViewBag.Order = order;
            return View(await _orders.PreviewEditAsync(id, Me, lines));
        }
        catch (BusinessRuleException ex)
        {
            Fail(ex);
            return Redirect($"/orders/{id}");
        }
    }

    // Re-price with the stored snapshot (BR17) and show the result before saving.
    [HttpPost("{id:int}/edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, int[] itemId, int[] quantity, string action, PaymentMethod? newMethod)
    {
        var lines = itemId.Zip(quantity, (i, q) => new CartLineInput(i, q)).Where(l => l.Quantity > 0).ToList();
        var order = await _orders.GetAsync(id, Me);
        try
        {
            if (action == "save")
            {
                await _orders.EditAsync(id, Me, lines, newMethod);
                Ok("Đã cập nhật đơn và tính lại giá theo snapshot lúc đặt.", "Order updated and re-priced with the placement snapshot.");
                return Redirect($"/orders/{id}");
            }
            ViewBag.Order = order;
            return View(await _orders.PreviewEditAsync(id, Me, lines));
        }
        catch (BusinessRuleException ex)
        {
            Fail(ex);
            ViewBag.Order = order;
            try { return View(await _orders.PreviewEditAsync(id, Me, lines)); }
            catch (BusinessRuleException) { return Redirect($"/orders/{id}/edit"); }
        }
    }

    [HttpPost("{id:int}/cancel")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        try
        {
            await _orders.CancelAsync(id, Me, "Cancelled by customer");
            Ok("Đã hủy đơn. Nếu bạn đã trả online, tiền được hoàn đủ.", "Order cancelled. An online payment is refunded in full.");
        }
        catch (BusinessRuleException ex)
        {
            Fail(ex);
        }
        return Redirect($"/orders/{id}");
    }
}
