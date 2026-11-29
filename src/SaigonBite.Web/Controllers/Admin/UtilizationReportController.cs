using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaigonBite.Business.Common;
using SaigonBite.Business.Hubs;
using SaigonBite.Business.Reports;

namespace SaigonBite.Web.Controllers.Admin;

// R2 Hub Utilization (FR26, owner 524H0169).
[Authorize(Roles = "Admin")]
[Route("admin/reports/utilization")]
public class UtilizationReportController : AppController
{
    private readonly IHubUtilizationReportService _utilization;
    private readonly IHubService _hubs;
    private readonly IClock _clock;

    public UtilizationReportController(IHubUtilizationReportService utilization, IHubService hubs, IClock clock)
    {
        _utilization = utilization;
        _hubs = hubs;
        _clock = clock;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(DateOnly? from, DateOnly? to, int? hubId, string? format)
    {
        var report = await _utilization.BuildAsync(ReportFilters.Build(_clock.VietnamNow, from, to, hubId));
        if (format == "csv")
        {
            var inv = CultureInfo.InvariantCulture;
            var sb = new StringBuilder("Hub,Active,Orders handled,Avg prep (min),Current load %,Quiet Kitchen discounts\n");
            foreach (var r in report.Rows)
                sb.AppendLine(string.Format(inv, "\"{0}\",{1},{2},{3:0.0},{4:0.0},{5}", r.Hub.Name, r.Hub.IsActive ? "yes" : "no",
                    r.OrdersHandled, r.AvgPrepMinutes, r.CurrentLoad.Load * 100, r.QuietKitchenDiscounts));
            return File(ReportFilters.Csv(sb), "text/csv", $"SaigonBite_R2_HubUtilization_{report.Filter.From:yyyyMMdd}-{report.Filter.To:yyyyMMdd}.csv");
        }
        ViewBag.Hubs = (await _hubs.ListAsync()).Select(r => r.Hub).ToList();
        return View("~/Views/Admin/Reports/Utilization.cshtml", report);
    }
}
