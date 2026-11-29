using Microsoft.EntityFrameworkCore;
using SaigonBite.Business.Common;
using SaigonBite.Data;
using SaigonBite.Data.Entities;

namespace SaigonBite.Business.Reports;

// R1 Revenue Report (FR25, owner 524H0055). Revenue = rounded Total of every order placed in the range,
// except Cancelled and Failed orders. By category: each order's Total is split over its brand categories in proportion
// to the line amounts, so the category column adds up to the same revenue as the payment-method column.
public sealed class RevenueReportService : IRevenueReportService
{
    private static readonly OrderStatus[] Excluded = { OrderStatus.Cancelled, OrderStatus.Failed };
    private readonly SaigonBiteDbContext _db;

    public RevenueReportService(SaigonBiteDbContext db) => _db = db;

    public async Task<RevenueReport> BuildAsync(ReportFilter filter, CancellationToken ct = default)
    {
        var inRange = InRange(filter);
        var counted = await inRange.Where(o => !Excluded.Contains(o.Status))
            .Select(o => new
            {
                o.Id, o.PaymentMethod, Total = o.Price.Total,
                Lines = o.Lines.Select(l => new { l.BrandCategory, l.LineTotal, Brand = l.MenuItem.Brand.Name }).ToList()
            })
            .AsSplitQuery()
            .ToListAsync(ct);
        var cancelled = await inRange.CountAsync(o => o.Status == OrderStatus.Cancelled, ct);
        var failed = await inRange.CountAsync(o => o.Status == OrderStatus.Failed, ct);
        var revenue = counted.Sum(o => o.Total);

        var categoryShares = counted.SelectMany(o =>
        {
            var sum = o.Lines.Sum(l => l.LineTotal);
            return o.Lines.GroupBy(l => l.BrandCategory).Select(g => new
            {
                Category = g.Key,
                Brands = g.Select(x => x.Brand).Distinct(),
                OrderId = o.Id,
                Amount = sum == 0 ? 0 : o.Total * g.Sum(x => x.LineTotal) / sum
            });
        }).ToList();

        var categoryTotals = categoryShares.GroupBy(x => x.Category)
            .Select(g => new
            {
                Category = g.Key,
                Brands = string.Join(", ", g.SelectMany(x => x.Brands).Distinct().OrderBy(b => b)),
                Orders = g.Select(x => x.OrderId).Distinct().Count(),
                Amount = g.Sum(x => x.Amount)
            })
            .ToList();

        // Round down first, then give one dong to each of the largest fractional shares until the total balances.
        var remainingDong = revenue - categoryTotals.Sum(c => decimal.Floor(c.Amount));
        var byCategory = categoryTotals
            .OrderByDescending(c => c.Amount - decimal.Floor(c.Amount))
            .ThenBy(c => c.Category, StringComparer.Ordinal)
            .Select((c, index) => new CategoryRevenue(c.Category, c.Brands, c.Orders,
                decimal.Floor(c.Amount) + (index < remainingDong ? 1m : 0m),
                revenue == 0 ? 0 : c.Amount / revenue))
            .OrderByDescending(c => c.Revenue)
            .ToList();

        var byMethod = counted.GroupBy(o => o.PaymentMethod)
            .Select(g => new MethodRevenue(g.Key, g.Count(), g.Sum(x => x.Total), revenue == 0 ? 0 : g.Sum(x => x.Total) / revenue))
            .OrderByDescending(m => m.Revenue).ToList();

        return new RevenueReport
        {
            Filter = filter, Revenue = revenue, OrdersCounted = counted.Count,
            CancelledExcluded = cancelled, FailedExcluded = failed, ByCategory = byCategory, ByMethod = byMethod
        };
    }

    public async Task<IReadOnlyList<DailyRevenue>> DailyAsync(ReportFilter filter, CancellationToken ct = default)
    {
        var rows = await InRange(filter).Where(o => !Excluded.Contains(o.Status))
            .Select(o => new { o.PlacedAtUtc, o.Price.Total }).ToListAsync(ct);
        var byDay = rows.GroupBy(r => DateOnly.FromDateTime(VietnamClock.ToVietnam(r.PlacedAtUtc)))
                        .ToDictionary(g => g.Key, g => (Count: g.Count(), Sum: g.Sum(x => x.Total)));
        var days = new List<DailyRevenue>();
        for (var d = filter.From; d <= filter.To; d = d.AddDays(1))
        {
            var v = byDay.GetValueOrDefault(d);
            days.Add(new DailyRevenue(d, v.Count, v.Sum));
        }
        return days;
    }

    private IQueryable<Order> InRange(ReportFilter filter)
    {
        var q = _db.Orders.AsNoTracking().Where(o => o.PlacedAtUtc >= filter.FromUtc && o.PlacedAtUtc < filter.ToUtcExclusive);
        return filter.HubId is null ? q : q.Where(o => o.HubId == filter.HubId);
    }
}
