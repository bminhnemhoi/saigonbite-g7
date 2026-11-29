using SaigonBite.Business.Common;
using SaigonBite.Business.Hubs;
using SaigonBite.Data.Entities;

namespace SaigonBite.Business.Reports;

// Date range in Vietnam local dates, both inclusive; optional hub.
public sealed record ReportFilter(DateOnly From, DateOnly To, int? HubId = null)
{
    public DateTime FromUtc => VietnamClock.ToUtc(From.ToDateTime(TimeOnly.MinValue));
    public DateTime ToUtcExclusive => VietnamClock.ToUtc(To.AddDays(1).ToDateTime(TimeOnly.MinValue));
}

public sealed record CategoryRevenue(string Category, string Brands, int Orders, decimal Revenue, decimal Share);
public sealed record MethodRevenue(PaymentMethod Method, int Orders, decimal Revenue, decimal Share);
public sealed record DailyRevenue(DateOnly Day, int Orders, decimal Revenue);

public sealed class RevenueReport
{
    public ReportFilter Filter { get; init; } = null!;
    public decimal Revenue { get; init; }
    public int OrdersCounted { get; init; }
    public int CancelledExcluded { get; init; }
    public int FailedExcluded { get; init; }
    public decimal AverageOrder => OrdersCounted == 0 ? 0 : Revenue / OrdersCounted;
    public IReadOnlyList<CategoryRevenue> ByCategory { get; init; } = Array.Empty<CategoryRevenue>();
    public IReadOnlyList<MethodRevenue> ByMethod { get; init; } = Array.Empty<MethodRevenue>();
}

// R1 Revenue Report (FR25). Implemented by RevenueReportService (UC1 owner); the dashboard reads it through this interface.
public interface IRevenueReportService
{
    Task<RevenueReport> BuildAsync(ReportFilter filter, CancellationToken ct = default);
    Task<IReadOnlyList<DailyRevenue>> DailyAsync(ReportFilter filter, CancellationToken ct = default);
}

public sealed record HubUtilizationRow(Hub Hub, int OrdersHandled, double? AvgPrepMinutes, HubLoadInfo CurrentLoad, int QuietKitchenDiscounts);

public sealed class HubUtilizationReport
{
    public ReportFilter Filter { get; init; } = null!;
    public IReadOnlyList<HubUtilizationRow> Rows { get; init; } = Array.Empty<HubUtilizationRow>();
    public int TotalOrders => Rows.Sum(r => r.OrdersHandled);
    public int TotalQuietDiscounts => Rows.Sum(r => r.QuietKitchenDiscounts);

    // Weighted by the orders each hub handled.
    public double? AvgPrepMinutes
    {
        get
        {
            var rows = Rows.Where(r => r.AvgPrepMinutes is not null && r.OrdersHandled > 0).ToList();
            var n = rows.Sum(r => r.OrdersHandled);
            return n == 0 ? null : rows.Sum(r => r.AvgPrepMinutes!.Value * r.OrdersHandled) / n;
        }
    }
}

public interface IHubUtilizationReportService
{
    Task<HubUtilizationReport> BuildAsync(ReportFilter filter, CancellationToken ct = default);
}
