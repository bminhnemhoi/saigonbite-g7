using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaigonBite.Business.Accounts;
using SaigonBite.Business.Catalog;
using SaigonBite.Business.Common;
using SaigonBite.Data.Entities;

using SaigonBite.Web.Infrastructure;

namespace SaigonBite.Web.Controllers.Admin;

// Supporting use cases owned by 524H0169: Menu & brands (A), Vouchers (C), User accounts (E).
[Authorize(Policy = GradingDemo.FullAdminPolicy)]
[Route("admin")]
public class AdminCatalogController : AppController
{
    private readonly ICatalogService _catalog;
    private readonly IAccountService _accounts;

    public AdminCatalogController(ICatalogService catalog, IAccountService accounts)
    {
        _catalog = catalog;
        _accounts = accounts;
    }

    [HttpGet("menu")]
    public async Task<IActionResult> Menu() => View("~/Views/Admin/Catalog/Menu.cshtml", await _catalog.BrandsWithItemsAsync());

    [HttpPost("menu/items/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateItem(int id, decimal price, bool available)
    {
        try
        {
            await _catalog.UpdateMenuItemAsync(id, price, available);
            Ok("Đã lưu món.", "Item saved.");
        }
        catch (BusinessRuleException ex)
        {
            Fail(ex);
        }
        return Redirect($"/admin/menu#item-{id}");
    }

    [HttpPost("menu/brands/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleBrand(int id, bool active)
    {
        await _catalog.SetBrandActiveAsync(id, active);
        return Redirect("/admin/menu");
    }

    [HttpGet("vouchers")]
    public async Task<IActionResult> Vouchers(int? edit)
    {
        var list = await _catalog.VouchersAsync();
        var v = edit is null ? null : list.FirstOrDefault(x => x.Id == edit);
        ViewBag.Edit = v is null ? new VoucherInput { ValidFrom = DateOnly.FromDateTime(DateTime.Today), ValidTo = DateOnly.FromDateTime(DateTime.Today.AddDays(30)) }
            : new VoucherInput { Id = v.Id, Code = v.Code, Type = v.Type, Value = v.Value, MaxDiscount = v.MaxDiscount, MinSubtotal = v.MinSubtotal,
                                 ValidFrom = v.ValidFrom, ValidTo = v.ValidTo, IsActive = v.IsActive };
        return View("~/Views/Admin/Catalog/Vouchers.cshtml", list);
    }

    [HttpPost("vouchers")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveVoucher(VoucherInput input)
    {
        try
        {
            await _catalog.SaveVoucherAsync(input);
            Ok("Đã lưu mã giảm giá.", "Voucher saved.");
            return Redirect("/admin/vouchers");
        }
        catch (BusinessRuleException ex)
        {
            Fail(ex);
            return Redirect(input.Id is null ? "/admin/vouchers" : $"/admin/vouchers?edit={input.Id}");
        }
    }

    [HttpPost("vouchers/{id:int}/active")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleVoucher(int id, bool active)
    {
        await _catalog.SetVoucherActiveAsync(id, active);
        return Redirect("/admin/vouchers");
    }

    [HttpGet("users")]
    public async Task<IActionResult> Users(UserRole? role) => View("~/Views/Admin/Catalog/Users.cshtml", await _accounts.ListUsersAsync(role));

    [HttpPost("users/{id:int}/active")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleUser(int id, bool active)
    {
        try
        {
            await _accounts.SetActiveAsync(id, active, Me);
        }
        catch (BusinessRuleException ex)
        {
            Fail(ex);
        }
        return BackOr("/admin/users");
    }
}
