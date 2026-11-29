using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaigonBite.Business.Common;
using SaigonBite.Business.Hubs;
using SaigonBite.Business.Reports;

namespace SaigonBite.Web.Controllers.Admin;

// R1 Revenue (FR25, owner 524H0055): by brand category and by payment method; Cancelled and Failed excluded.
[Authorize(Roles = "Admin")]
[Route("admin/reports/revenue")]
public class RevenueReportController : AppController
{
    private readonly IRevenueReportService _revenue;
    private readonly IHubService _hubs;
    private readonly IClock _clock;

    public RevenueReportController(IRevenueReportService revenue, IHubService hubs, IClock clock)
    {
        _revenue = revenue;
        _hubs = hubs;
        _clock = clock;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(DateOnly? from, DateOnly? to, int? hubId, string? format)
    {
        var report = await _revenue.BuildAsync(ReportFilters.Build(_clock.VietnamNow, from, to, hubId));
        if (format == "csv")
        {
            var inv = CultureInfo.InvariantCulture;
            var sb = new StringBuilder("Section,Key,Orders,Revenue VND,Share %\n");
            foreach (var c in report.ByCategory)
                sb.AppendLine(string.Format(inv, "Category,\"{0} ({1})\",{2},{3:0},{4:0.0}", c.Category, c.Brands, c.Orders, c.Revenue, c.Share * 100));
            foreach (var m in report.ByMethod)
                sb.AppendLine(string.Format(inv, "Payment method,{0},{1},{2:0},{3:0.0}", m.Method, m.Orders, m.Revenue, m.Share * 100));
            sb.AppendLine(string.Format(inv, "Total,All,{0},{1:0},100", report.OrdersCounted, report.Revenue));
            return File(ReportFilters.Csv(sb), "text/csv", $"SaigonBite_R1_Revenue_{report.Filter.From:yyyyMMdd}-{report.Filter.To:yyyyMMdd}.csv");
        }
        ViewBag.Hubs = (await _hubs.ListAsync()).Select(r => r.Hub).ToList();
        return View("~/Views/Admin/Reports/Revenue.cshtml", report);
    }
}
