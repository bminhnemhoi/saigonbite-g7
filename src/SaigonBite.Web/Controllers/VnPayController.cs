using System.Data.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SaigonBite.Business.Common;
using SaigonBite.Business.Orders;
using SaigonBite.Business.Payments.VnPay;
using SaigonBite.Data.Entities;
using SaigonBite.Web.Infrastructure;

namespace SaigonBite.Web.Controllers;

[Route("checkout/vnpay")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class VnPayController(VnPaySandbox sandbox, IOrderService orders, ILogger<VnPayController> logger) : AppController
{
    [AllowAnonymous]
    [HttpGet("ipn")]
    public async Task<IActionResult> Notify(CancellationToken ct)
    {
        var notification = ReadNotification();
        if (notification is null)
            return Acknowledge("97", "Invalid signature or notification");

        try
        {
            var code = await orders.ApplyVnPayNotificationAsync(notification, ct);
            return Acknowledge(code, code switch
            {
                "00" => "Confirm success",
                "01" => "Order not found",
                "02" => "Order already confirmed",
                "04" => "Invalid amount",
                _ => "Unknown error"
            });
        }
        catch (Exception ex) when (ex is DbException or DbUpdateException or BusinessRuleException)
        {
            logger.LogWarning(ex, "Could not record VNPay result for order {OrderId}", notification.OrderId);
            return Acknowledge("99", "Retry later");
        }
    }

    [Authorize(Roles = "Customer")]
    [HttpGet("return")]
    public async Task<IActionResult> Return(CancellationToken ct)
    {
        var notification = ReadNotification();
        if (notification is null) return BadRequest();
        var order = await orders.GetAsync(notification.OrderId, Me, ct);
        if (order.Payment is not { Method: PaymentMethod.VnPay } payment
            || payment.ProviderReference != notification.Reference
            || VnPaySandbox.MinorUnits(payment.Amount) != notification.Amount)
            return BadRequest();

        if (payment.Status == PaymentStatus.ApprovalRequired)
            Ok("Đang chờ VNPay xác nhận. Hãy tải lại trang để cập nhật.",
               "Waiting for VNPay confirmation. Refresh the page for the latest status.");
        return Redirect($"/orders/{order.Id}");
    }

    private VnPayNotification? ReadNotification()
    {
        var fields = Request.Query.Where(pair => pair.Key.StartsWith("vnp_", StringComparison.Ordinal)).ToList();
        return fields.Any(pair => pair.Value.Count != 1) ? null
            : sandbox.ReadNotification(fields.ToDictionary(pair => pair.Key, pair => pair.Value.ToString(), StringComparer.Ordinal));
    }

    private IActionResult Acknowledge(string code, string message) =>
        new JsonResult(new Dictionary<string, string> { ["RspCode"] = code, ["Message"] = message });
}
