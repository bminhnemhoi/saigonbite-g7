using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SaigonBite.Business.Accounts;
using SaigonBite.Business.Common;
using SaigonBite.Business.Orders;
using SaigonBite.Data;
using SaigonBite.Data.Entities;
using SaigonBite.Web.Infrastructure;

namespace SaigonBite.Web.Controllers;

[Route("demo")]
[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class DemoController(GradingDemo demo, SaigonBiteDbContext db, IOrderService orders, CartStore cart,
    AreaSelection area) : AppController
{
    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        if (!demo.Enabled) return NotFound();

        GradingDemo.OrderSummary? recent = null;
        if (HttpContext.Session.GetInt32(GradingDemo.FocusKey) is int id)
        {
            var local = GradingDemo.Profiles.Single(profile => profile.Key == "local").Email;
            var tourist = GradingDemo.Profiles.Single(profile => profile.Key == "tourist").Email;
            recent = await db.Orders.AsNoTracking()
                .Where(order => order.Id == id && (order.Customer.Email == local || order.Customer.Email == tourist))
                .Select(order => new GradingDemo.OrderSummary(order.Code, order.Status,
                    order.Customer.Email == local ? "local" : "tourist"))
                .SingleOrDefaultAsync();
        }
        return View(recent);
    }

    [HttpPost("switch")]
    public async Task<IActionResult> Switch(string role, int? orderId, bool newOrder, string? destination)
    {
        if (!demo.Enabled) return NotFound();
        var profile = GradingDemo.Profiles.FirstOrDefault(item => item.Key == role);
        if (profile is null || (newOrder && profile.Role != UserRole.Customer)) return BadRequest();
        var directPath = destination switch
        {
            "dashboard" => "/admin",
            "hubs" => "/admin/hubs",
            "revenue" => "/admin/reports/revenue",
            "utilization" => "/admin/reports/utilization",
            _ => null
        };
        if (destination is not null && (directPath is null || profile.Role != UserRole.Admin)) return BadRequest();

        var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(item =>
            item.Email == profile.Email && item.Role == profile.Role && item.IsActive);
        if (user is null || user is Customer { IsVerified: false }) return NotFound();

        var principal = CurrentUser.ToPrincipal(new SignedInUser(user.Id, user.FullName, user.Role,
            (user as Customer)?.CustomerType, user.HubId, L.Code));
        ((ClaimsIdentity)principal.Identity!).AddClaim(new Claim(GradingDemo.Claim, role));
        if (User.Identity?.IsAuthenticated != true || User.UserId() != user.Id) cart.Clear();
        var focus = orderId ?? HttpContext.Session.GetInt32(GradingDemo.FocusKey);
        await HttpContext.SignInAsync(principal);

        if (directPath is not null) return Redirect(directPath);
        if (newOrder)
        {
            if (cart.Get().Count == 0)
            {
                var deliveryArea = await db.DeliveryAreas.AsNoTracking()
                    .Where(item => item.IsActive && item.Name == GradingDemo.StartArea)
                    .Select(item => (int?)item.Id).SingleOrDefaultAsync();
                if (deliveryArea is int areaId) area.Set(areaId);
            }
            return Redirect(profile.Path);
        }
        if (focus is not int id) return Redirect(profile.Path);
        try
        {
            var order = await orders.GetAsync(id, principal.ToActor());
            HttpContext.Session.SetInt32(GradingDemo.FocusKey, id);
            return Redirect(profile.Role switch
            {
                UserRole.Customer => $"/orders/{id}",
                UserRole.Admin when order.Status == OrderStatus.Ready => $"/admin/orders?status=Ready#order-{id}",
                UserRole.Admin => $"/admin/orders/{id}",
                _ => $"{profile.Path}#order-{order.Id}"
            });
        }
        catch (Exception ex) when (ex is ForbiddenException or NotFoundException)
        {
            return Redirect(profile.Path);
        }
    }
}
