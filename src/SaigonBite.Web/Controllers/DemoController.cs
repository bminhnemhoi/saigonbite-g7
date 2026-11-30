using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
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
public sealed class DemoController(GradingDemo demo, SaigonBiteDbContext db, IOrderService orders, CartStore cart) : AppController
{
    [HttpGet("")]
    public IActionResult Index() => demo.Enabled ? View() : NotFound();

    [HttpPost("unlock")]
    [EnableRateLimiting("grading-code")]
    public IActionResult Unlock(string? code, int? orderId)
    {
        if (!demo.Enabled) return NotFound();
        if (!demo.Unlock(HttpContext, code))
            TempData["err"] = L["Mã chưa đúng hoặc đã hết hạn.", "The code is incorrect or has expired."];
        return RedirectToAction(nameof(Index), new { orderId });
    }

    [HttpPost("switch")]
    public async Task<IActionResult> Switch(string role, int? orderId)
    {
        if (!demo.Enabled) return NotFound();
        var profile = GradingDemo.Profiles.FirstOrDefault(item => item.Key == role);
        if (profile is null) return BadRequest();
        if (profile.Role != UserRole.Customer && !demo.HasGrant(HttpContext)) return Forbid();

        var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(item =>
            item.Email == profile.Email && item.Role == profile.Role && item.IsActive);
        if (user is null || user is Customer { IsVerified: false }) return NotFound();

        var principal = CurrentUser.ToPrincipal(new SignedInUser(user.Id, user.FullName, user.Role,
            (user as Customer)?.CustomerType, user.HubId, L.Code));
        ((ClaimsIdentity)principal.Identity!).AddClaim(new Claim(GradingDemo.Claim, role));
        if (User.Identity?.IsAuthenticated != true || User.UserId() != user.Id) cart.Clear();
        var focus = orderId ?? HttpContext.Session.GetInt32(GradingDemo.FocusKey);
        await HttpContext.SignInAsync(principal);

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
