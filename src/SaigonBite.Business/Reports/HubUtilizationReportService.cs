using Microsoft.EntityFrameworkCore;
using SaigonBite.Business.Hubs;
using SaigonBite.Data;
using SaigonBite.Data.Entities;

namespace SaigonBite.Business.Reports;

// R2 Hub Utilization (FR26, owner 524H0169). For each hub in the date range:
//  - orders handled: orders the kitchen accepted (a Confirmed row exists in the history),
//  - average preparation time: Confirmed -> Ready, from OrderStatusHistory,
//  - current load: (Confirmed + Preparing) / capacity right now,
//  - Quiet Kitchen discounts granted: orders placed with Q > 0 that were not cancelled.
// Inactive hubs stay in the report (A-07).
public sealed class HubUtilizationReportService : IHubUtilizationReportService
{
    private readonly SaigonBiteDbContext _db;
    private readonly IHubLoadService _load;

    public HubUtilizationReportService(SaigonBiteDbContext db, IHubLoadService load)
    {
        _db = db;
        _load = load;
    }

    public async Task<HubUtilizationReport> BuildAsync(ReportFilter filter, CancellationToken ct = default)
    {
        var orders = _db.Orders.Where(o => o.PlacedAtUtc >= filter.FromUtc && o.PlacedAtUtc < filter.ToUtcExclusive);
        if (filter.HubId is not null) orders = orders.Where(o => o.HubId == filter.HubId);

        var stamps = await _db.OrderStatusHistory
            .Where(h => (h.ToStatus == OrderStatus.Confirmed || h.ToStatus == OrderStatus.Ready) && orders.Any(o => o.Id == h.OrderId))
            .Select(h => new { h.OrderId, h.ToStatus, h.AtUtc })
            .ToListAsync(ct);
        var hubOf = await orders.Select(o => new { o.Id, o.HubId }).ToDictionaryAsync(x => x.Id, x => x.HubId, ct);
        var quiet = await orders.Where(o => o.Price.QuietKitchenDiscount > 0 && o.Status != OrderStatus.Cancelled)
            .GroupBy(o => o.HubId).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count, ct);

        var perOrder = stamps.GroupBy(s => s.OrderId).Select(g => new
        {
            OrderId = g.Key,
            Confirmed = g.Where(x => x.ToStatus == OrderStatus.Confirmed).Select(x => (DateTime?)x.AtUtc).Min(),
            Ready = g.Where(x => x.ToStatus == OrderStatus.Ready).Select(x => (DateTime?)x.AtUtc).Min()
        }).Where(x => x.Confirmed is not null).ToList();

        var hubs = await _db.Hubs.AsNoTracking().OrderByDescending(h => h.IsActive).ThenBy(h => h.Code).ToListAsync(ct);
        if (filter.HubId is not null) hubs = hubs.Where(h => h.Id == filter.HubId).ToList();
        var loads = await _load.GetAllAsync(ct);

        var rows = hubs.Select(h =>
        {
            var handled = perOrder.Where(p => hubOf[p.OrderId] == h.Id).ToList();
            var prep = handled.Where(p => p.Ready is not null).Select(p => (p.Ready!.Value - p.Confirmed!.Value).TotalMinutes).ToList();
            return new HubUtilizationRow(h, handled.Count, prep.Count == 0 ? null : prep.Average(), loads[h.Id], quiet.GetValueOrDefault(h.Id));
        }).ToList();

        return new HubUtilizationReport { Filter = filter, Rows = rows };
    }
}
