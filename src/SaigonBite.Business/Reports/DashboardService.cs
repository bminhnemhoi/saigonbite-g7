using Microsoft.EntityFrameworkCore;
using SaigonBite.Business.Catalog;
using SaigonBite.Business.Hubs;
using SaigonBite.Data;
using SaigonBite.Data.Entities;

namespace SaigonBite.Business.Reports;

public sealed record HubLoadTile(int HubId, string Code, string Name, bool IsActive, HubLoadInfo Load);

public sealed class DashboardData
{
    public ReportFilter Filter { get; init; } = null!;
    public RevenueReport Revenue { get; init; } = null!;
    public HubUtilizationReport Utilization { get; init; } = null!;
    public IReadOnlyList<DailyRevenue> Daily { get; init; } = Array.Empty<DailyRevenue>();
    public IReadOnlyList<HubLoadTile> Loads { get; init; } = Array.Empty<HubLoadTile>();
    public IReadOnlyDictionary<OrderStatus, int> OrdersByState { get; init; } = new Dictionary<OrderStatus, int>();
    public bool HeavyRain { get; init; }

    public int QuietKitchenOrders => Utilization.TotalQuietDiscounts;
    public decimal QuietKitchenShare => Revenue.OrdersCounted == 0 ? 0 : (decimal)QuietKitchenOrders / Revenue.OrdersCounted;
}

public interface IDashboardService
{
    Task<DashboardData> BuildAsync(ReportFilter filter, CancellationToken ct = default);
    Task<IReadOnlyList<HubLoadTile>> LiveLoadAsync(CancellationToken ct = default);
}

// Tier 4 (b) Admin dashboard (FR37, owner 524H0169). It reuses the R1 and R2 services, so with the same
// filter the numbers on the dashboard are the numbers in the reports (acceptance criterion of FR37).
public sealed class DashboardService : IDashboardService
{
    private readonly SaigonBiteDbContext _db;
    private readonly IRevenueReportService _revenue;
    private readonly IHubUtilizationReportService _utilization;
    private readonly IHubLoadService _load;
    private readonly ISettingsService _settings;

    public DashboardService(SaigonBiteDbContext db, IRevenueReportService revenue, IHubUtilizationReportService utilization,
                            IHubLoadService load, ISettingsService settings)
    {
        _db = db;
        _revenue = revenue;
        _utilization = utilization;
        _load = load;
        _settings = settings;
    }

    public async Task<DashboardData> BuildAsync(ReportFilter filter, CancellationToken ct = default)
    {
        var revenue = await _revenue.BuildAsync(filter, ct);
        var utilization = await _utilization.BuildAsync(filter, ct);

        // Trend: the 14 days that end on the filter's last day.
        var trend = await _revenue.DailyAsync(filter with { From = filter.To.AddDays(-13) }, ct);

        var states = _db.Orders.AsQueryable();
        if (filter.HubId is not null) states = states.Where(o => o.HubId == filter.HubId);
        var byState = await states.Where(o => o.Status != OrderStatus.Delivered && o.Status != OrderStatus.Cancelled && o.Status != OrderStatus.Failed)
            .GroupBy(o => o.Status).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count, ct);

        return new DashboardData
        {
            Filter = filter,
            Revenue = revenue,
            Utilization = utilization,
            Daily = trend,
            Loads = await LiveLoadAsync(ct),
            OrdersByState = byState,
            HeavyRain = await _settings.IsHeavyRainAsync(ct)
        };
    }

    public async Task<IReadOnlyList<HubLoadTile>> LiveLoadAsync(CancellationToken ct = default)
    {
        var loads = await _load.GetAllAsync(ct);
        var hubs = await _db.Hubs.AsNoTracking().OrderByDescending(h => h.IsActive).ThenBy(h => h.Code).ToListAsync(ct);
        return hubs.Select(h => new HubLoadTile(h.Id, h.Code, h.Name, h.IsActive, loads[h.Id]))
                   .OrderByDescending(t => t.IsActive).ThenByDescending(t => t.Load.Load).ToList();
    }
}
