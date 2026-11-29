using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaigonBite.Business.Pricing;
using SaigonBite.Web.Infrastructure;

namespace SaigonBite.Web.Controllers;

// Builds the order lines before checkout. Limits are checked again by PricingService (BR12).
[Authorize(Roles = "Customer")]
[Route("cart")]
public class CartController : AppController
{
    private readonly CartStore _cart;
    public CartController(CartStore cart) => _cart = cart;

    [HttpPost("add")]
    [ValidateAntiForgeryToken]
    public IActionResult Add(int hubId, int menuItemId, int quantity = 1)
    {
        var cart = _cart.Get();
        if (cart.HubId is not null && cart.HubId != hubId && cart.Items.Count > 0)
        {
            TempData["err"] = L["BR12 · Giỏ hàng chỉ chứa món của một bếp. Hãy thanh toán hoặc xoá giỏ trước khi đổi bếp.",
                                 "BR12 · A cart holds items of one hub. Check out or empty the cart before changing hub."];
            return Redirect($"/hubs/{hubId}/menu");
        }
        cart.HubId = hubId;
        var line = cart.Items.FirstOrDefault(i => i.MenuItemId == menuItemId);
        if (line is null)
        {
            if (cart.Items.Count >= PricingService.MaxLines)
            {
                TempData["err"] = L["BR12 · Một đơn có tối đa 30 dòng món.", "BR12 · An order can have at most 30 lines."];
                return Redirect($"/hubs/{hubId}/menu");
            }
            cart.Items.Add(new CartItem { MenuItemId = menuItemId, Quantity = Math.Clamp(quantity, 1, PricingService.MaxQuantityPerLine) });
        }
        else
        {
            line.Quantity = Math.Min(line.Quantity + Math.Max(quantity, 1), PricingService.MaxQuantityPerLine);
        }
        _cart.Save(cart);
        return Redirect($"/hubs/{hubId}/menu#cart");
    }

    [HttpPost("set")]
    [ValidateAntiForgeryToken]
    public IActionResult Set(int menuItemId, int quantity, string? back)
    {
        var cart = _cart.Get();
        var line = cart.Items.FirstOrDefault(i => i.MenuItemId == menuItemId);
        if (line is not null)
        {
            if (quantity <= 0) cart.Items.Remove(line);
            else line.Quantity = Math.Min(quantity, PricingService.MaxQuantityPerLine);
        }
        if (cart.Items.Count == 0) cart.HubId = null;
        _cart.Save(cart);
        return LocalRedirect(back is not null && Url.IsLocalUrl(back) ? back : "/checkout");
    }

    [HttpPost("clear")]
    [ValidateAntiForgeryToken]
    public IActionResult Clear()
    {
        _cart.Clear();
        return Redirect("/hubs");
    }
}
