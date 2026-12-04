using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaigonBite.Business.Common;
using SaigonBite.Business.Hubs;
using SaigonBite.Business.Orders;
using SaigonBite.Business.Payments;
using SaigonBite.Data.Entities;
using SaigonBite.Web.Infrastructure;

namespace SaigonBite.Web.Controllers;

// UC1 Create: checkout shows every BR10 line and only the payment methods of the customer's group (BR13, BR14).
[Authorize(Roles = "Customer")]
[Route("checkout")]
public class CheckoutController : AppController
{
    private readonly IOrderService _orders;
    private readonly IHubLoadService _load;
    private readonly CartStore _cart;
    private readonly AreaSelection _area;

    public CheckoutController(IOrderService orders, IHubLoadService load, CartStore cart, AreaSelection area)
    {
        _orders = orders;
        _load = load;
        _cart = cart;
        _area = area;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var cart = _cart.Get();
        if (cart.HubId is null || cart.Items.Count == 0)
        {
            TempData["err"] = L["Giỏ hàng đang trống. Hãy chọn bếp và thêm món để tiếp tục.", "Your cart is empty. Choose a kitchen and add items to continue."];
            return Redirect("/hubs");
        }
        var areaId = await _area.CurrentIdAsync();
        try
        {
            var preview = await _orders.PreviewAsync(BuildRequest(cart, areaId));
            ViewBag.Cart = cart;
            return View(preview);
        }
        catch (BusinessRuleException ex)
        {
            Fail(ex);
            // A-04: a full hub (or one out of range) suggests active hubs below 90% within 8 km.
            if (ex.RuleId is "BR8" or "BR2" or "FR24")
            {
                ViewBag.Alternatives = await _load.AlternativesAsync(areaId, cart.HubId.Value);
                ViewBag.RuleId = ex.RuleId;
                return View("Blocked");
            }
            return Redirect($"/hubs/{cart.HubId}/menu");
        }
    }

    [HttpPost("details")]
    [ValidateAntiForgeryToken]
    public IActionResult Details(string? voucherCode, string? addressNote)
    {
        var cart = _cart.Get();
        cart.VoucherCode = string.IsNullOrWhiteSpace(voucherCode) ? null : voucherCode.Trim().ToUpperInvariant();
        cart.AddressNote = addressNote?.Trim();
        _cart.Save(cart);
        return Redirect("/checkout");
    }

    [HttpPost("place")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Place(string method, string? addressNote)
    {
        var grading = User.FindFirst(GradingDemo.Claim)?.Value;
        var simulateVnPay = method == "VnPaySimulation";
        if (simulateVnPay && grading != "local") return Forbid();
        if (simulateVnPay) method = nameof(PaymentMethod.VnPay);
        if (!Enum.TryParse<PaymentMethod>(method, out var selected) || !Enum.IsDefined(selected))
            return BadRequest();
        var cart = _cart.Get();
        if (cart.HubId is null || cart.Items.Count == 0)
        {
            TempData["err"] = L["Giỏ hàng đang trống. Hãy chọn bếp và thêm món để tiếp tục.", "Your cart is empty. Choose a kitchen and add items to continue."];
            return Redirect("/hubs");
        }
        cart.AddressNote = addressNote?.Trim();
        _cart.Save(cart);
        try
        {
            var result = await _orders.PlaceAsync(BuildRequest(cart, await _area.CurrentIdAsync()), selected, order => new PaymentContext(
                ReturnUrl: Absolute($"/checkout/paypal/return?orderId={order.Id}"),
                CancelUrl: Absolute($"/checkout/paypal/cancel?orderId={order.Id}"),
                SimulatedApprovalUrl: $"/checkout/paypal/simulate?orderId={order.Id}")
                { ClientIp = HttpContext.Connection.RemoteIpAddress?.ToString(), SimulateVnPay = simulateVnPay });
            if (grading is not null) HttpContext.Session.SetInt32(GradingDemo.FocusKey, result.OrderId);
            _cart.Clear();
            if (result.RedirectUrl is not null) return Redirect(result.RedirectUrl);
            Ok($"Đặt đơn {result.Code} thành công.", $"Order {result.Code} is placed.");
            return Redirect($"/orders/{result.OrderId}");
        }
        catch (BusinessRuleException ex)
        {
            Fail(ex);
            return Redirect("/checkout");
        }
    }

    // ---- PayPal sandbox return (FR36) ----

    [HttpGet("paypal/return")]
    public async Task<IActionResult> PayPalReturn(int orderId)
    {
        try
        {
            var order = await _orders.CompleteApprovalAsync(orderId, Me);
            return Redirect($"/checkout/paypal/done/{order.Id}");
        }
        catch (BusinessRuleException ex)
        {
            Fail(ex);
            return Redirect($"/orders/{orderId}");
        }
    }

    [HttpGet("paypal/cancel")]
    public async Task<IActionResult> PayPalCancel(int orderId)
    {
        await _orders.AbandonApprovalAsync(orderId, Me, "Buyer cancelled on PayPal");
        TempData["err"] = L["Bạn đã hủy thanh toán PayPal. Đơn đã được hủy và bạn không bị trừ tiền.",
                             "You cancelled the PayPal payment. The order was cancelled and nothing was charged."];
        return Redirect($"/orders/{orderId}");
    }

    [HttpGet("paypal/done/{orderId:int}")]
    public async Task<IActionResult> PayPalDone(int orderId)
    {
        var order = await _orders.GetAsync(orderId, Me);
        return order.Payment is { Method: PaymentMethod.PayPal, Status: PaymentStatus.Paid }
            ? View(order) : Redirect($"/orders/{orderId}");
    }

    // Shown only when PayPal sandbox keys are not configured. Clearly marked as a simulation.
    [HttpGet("paypal/simulate")]
    public async Task<IActionResult> PayPalSimulate(int orderId)
    {
        var order = await _orders.GetAsync(orderId, Me);
        return order.Payment is { Method: PaymentMethod.PayPal, Status: PaymentStatus.ApprovalRequired, ProviderReference: { } reference }
            && reference.StartsWith("SIM-", StringComparison.Ordinal)
            ? View(order) : Redirect($"/orders/{orderId}");
    }

    private CheckoutRequest BuildRequest(Cart cart, int areaId) => new()
    {
        CustomerId = User.UserId(),
        HubId = cart.HubId!.Value,
        DeliveryAreaId = areaId,
        AddressNote = cart.AddressNote ?? "",
        Lines = cart.Items.Select(i => new CartLineInput(i.MenuItemId, i.Quantity)).ToList(),
        VoucherCode = cart.VoucherCode
    };

    private string Absolute(string path) => $"{base.Request.Scheme}://{base.Request.Host}{path}";
}
