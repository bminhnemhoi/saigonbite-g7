using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaigonBite.Business.Catalog;
using SaigonBite.Business.Common;
using SaigonBite.Business.Hubs;
using SaigonBite.Business.Reports;
using SaigonBite.Web.Infrastructure;

namespace SaigonBite.Web.Controllers.Admin;

// Tier 4 (b) interactive Admin dashboard (FR37, owner 524H0169).
[Authorize(Roles = "Admin")]
[Route("admin")]
public class AdminDashboardController : AppController
{
    private readonly IDashboardService _dashboard;
    private readonly ISettingsService _settings;
    private readonly IHubService _hubs;
    private readonly IClock _clock;

    public AdminDashboardController(IDashboardService dashboard, ISettingsService settings, IHubService hubs, IClock clock)
    {
        _dashboard = dashboard;
        _settings = settings;
        _hubs = hubs;
        _clock = clock;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(DateOnly? from, DateOnly? to, int? hubId)
    {
        var today = DateOnly.FromDateTime(_clock.VietnamNow);
        var filter = new ReportFilter(from ?? today, to ?? today, hubId);
        if (filter.To < filter.From) filter = filter with { To = filter.From };
        ViewBag.Hubs = (await _hubs.ListAsync()).Select(r => r.Hub).ToList();
        ViewBag.Now = _clock.VietnamNow;
        return View("~/Views/Admin/Dashboard/Index.cshtml", await _dashboard.BuildAsync(filter));
    }

    // Polled every 15 seconds by the dashboard to refresh the live hub load without reloading the page.
    [HttpGet("dashboard/live")]
    public async Task<IActionResult> Live()
    {
        var tiles = await _dashboard.LiveLoadAsync();
        return Json(new
        {
            at = _clock.VietnamNow.ToString("HH:mm:ss"),
            hubs = tiles.Select(t => new
            {
                t.HubId, t.Code, t.Name, t.IsActive, active = t.Load.ActiveOrders, capacity = t.Load.Capacity,
                load = Math.Round(t.Load.Load * 100, 1), band = t.Load.Band.ToString()
            })
        });
    }

    // Heavy-rain flag (BR5). Placed orders keep the flag stored in their snapshot (BR17).
    [HttpPost("rain")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rain(bool on, string? back)
    {
        await _settings.SetHeavyRainAsync(on, Me);
        Ok(on ? "Đã bật cờ mưa lớn: đơn mới cộng 10.000đ." : "Đã tắt cờ mưa lớn.",
           on ? "Heavy rain is on: new orders add 10,000 ₫." : "Heavy rain is off.");
        return LocalRedirect(back is not null && Url.IsLocalUrl(back) ? back : "/admin");
    }
}
