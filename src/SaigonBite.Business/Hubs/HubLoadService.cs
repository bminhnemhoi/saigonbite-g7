using Microsoft.EntityFrameworkCore;
using SaigonBite.Business.Common;
using SaigonBite.Data;
using SaigonBite.Data.Entities;

namespace SaigonBite.Business.Hubs;

public enum LoadBand { Quiet, Normal, Full }

public sealed record HubLoadInfo(int HubId, int ActiveOrders, int Capacity, decimal Load)
{
    public LoadBand Band => HubLoadService.BandOf(Load);
    public bool CanAccept => Load < Rules.FullHubThreshold;
}

public sealed record HubOption(Hub Hub, decimal DistanceKm, HubLoadInfo Load)
{
    public bool InRange => DistanceKm <= Rules.MaxDistanceKm;
    public bool CanOrder => Hub.IsActive && InRange && Load.CanAccept;
}

public interface IHubLoadService
{
    Task<HubLoadInfo> GetAsync(int hubId, CancellationToken ct = default);
    Task<IReadOnlyDictionary<int, HubLoadInfo>> GetAllAsync(CancellationToken ct = default);

    // Active hubs a customer at this delivery area can see, nearest first.
    Task<IReadOnlyList<HubOption>> HubsForAreaAsync(int deliveryAreaId, CancellationToken ct = default);

    // A-04: active hubs below 90% load within 8 km of the same address.
    Task<IReadOnlyList<HubOption>> AlternativesAsync(int deliveryAreaId, int excludeHubId, CancellationToken ct = default);
}

// Load = (orders in Confirmed or Preparing) / capacity, compared unrounded (BR8, A-06).
// A Placed order is not counted, so customers who check out at the same moment see the same load.
public sealed class HubLoadService : IHubLoadService
{
    public static readonly OrderStatus[] LoadStatuses = { OrderStatus.Confirmed, OrderStatus.Preparing };

    private readonly SaigonBiteDbContext _db;
    public HubLoadService(SaigonBiteDbContext db) => _db = db;

    public static LoadBand BandOf(decimal load) =>
        load >= Rules.FullHubThreshold ? LoadBand.Full
        : load < Rules.QuietKitchenThreshold ? LoadBand.Quiet
        : LoadBand.Normal;

    public static decimal Compute(int activeOrders, int capacity) =>
        capacity <= 0 ? 1m : (decimal)activeOrders / capacity;

    public async Task<HubLoadInfo> GetAsync(int hubId, CancellationToken ct = default)
    {
        var capacity = await _db.Hubs.Where(h => h.Id == hubId).Select(h => h.Capacity).SingleAsync(ct);
        var active = await _db.Orders.CountAsync(o => o.HubId == hubId && LoadStatuses.Contains(o.Status), ct);
        return new HubLoadInfo(hubId, active, capacity, Compute(active, capacity));
    }

    public async Task<IReadOnlyDictionary<int, HubLoadInfo>> GetAllAsync(CancellationToken ct = default)
    {
        var counts = await _db.Orders.Where(o => LoadStatuses.Contains(o.Status))
            .GroupBy(o => o.HubId).Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count, ct);
        var hubs = await _db.Hubs.Select(h => new { h.Id, h.Capacity }).ToListAsync(ct);
        return hubs.ToDictionary(h => h.Id, h =>
        {
            var active = counts.GetValueOrDefault(h.Id);
            return new HubLoadInfo(h.Id, active, h.Capacity, Compute(active, h.Capacity));
        });
    }

    public async Task<IReadOnlyList<HubOption>> HubsForAreaAsync(int deliveryAreaId, CancellationToken ct = default)
    {
        var rows = await _db.HubDistances
            .Where(d => d.DeliveryAreaId == deliveryAreaId && d.Hub.IsActive)
            .Include(d => d.Hub).ThenInclude(h => h.HubBrands).ThenInclude(hb => hb.Brand)
            .ToListAsync(ct);
        var loads = await GetAllAsync(ct);
        return rows.Select(d => new HubOption(d.Hub, d.DistanceKm, loads[d.HubId]))
                   .OrderBy(o => o.DistanceKm).ToList();
    }

    public async Task<IReadOnlyList<HubOption>> AlternativesAsync(int deliveryAreaId, int excludeHubId, CancellationToken ct = default) =>
        (await HubsForAreaAsync(deliveryAreaId, ct)).Where(o => o.Hub.Id != excludeHubId && o.CanOrder).ToList();
}
