using Microsoft.EntityFrameworkCore;
using SaigonBite.Business.Common;
using SaigonBite.Data;
using SaigonBite.Data.Entities;

namespace SaigonBite.Business.Hubs;

public sealed class HubInput
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string District { get; set; } = "";
    public string Address { get; set; } = "";
    public int Capacity { get; set; }
    public List<int> BrandIds { get; set; } = new();

    // Road distance from the hub to each delivery area, in km. Empty = the hub does not serve that area.
    public Dictionary<int, decimal?> DistancesKm { get; set; } = new();
}

public sealed record HubRow(Hub Hub, HubLoadInfo Load, int ActiveOrders, IReadOnlyList<Brand> Brands);

public interface IHubService
{
    Task<IReadOnlyList<HubRow>> ListAsync(CancellationToken ct = default);
    Task<Hub> GetAsync(int id, CancellationToken ct = default);
    Task<int> CreateAsync(HubInput input, CancellationToken ct = default);
    Task UpdateAsync(int id, HubInput input, CancellationToken ct = default);
    Task DeactivateAsync(int id, CancellationToken ct = default);
    Task ReactivateAsync(int id, CancellationToken ct = default);
    Task<int> CountActiveOrdersAsync(int hubId, CancellationToken ct = default);
}

// UC2 Manage Hubs & Capacity (owner 524H0169): create, read with live load, update, deactivate (soft-delete).
public sealed class HubService : IHubService
{
    // Orders that still need the kitchen or a shipper (A-07).
    public static readonly OrderStatus[] ActiveStatuses =
        { OrderStatus.Placed, OrderStatus.Confirmed, OrderStatus.Preparing, OrderStatus.Ready, OrderStatus.OutForDelivery };

    private readonly SaigonBiteDbContext _db;
    private readonly IHubLoadService _load;
    private readonly IClock _clock;

    public HubService(SaigonBiteDbContext db, IHubLoadService load, IClock clock)
    {
        _db = db;
        _load = load;
        _clock = clock;
    }

    public async Task<IReadOnlyList<HubRow>> ListAsync(CancellationToken ct = default)
    {
        var hubs = await _db.Hubs.Include(h => h.HubBrands).ThenInclude(hb => hb.Brand)
            .OrderByDescending(h => h.IsActive).ThenBy(h => h.Code).ToListAsync(ct);
        var loads = await _load.GetAllAsync(ct);
        var active = await _db.Orders.Where(o => ActiveStatuses.Contains(o.Status))
            .GroupBy(o => o.HubId).Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count, ct);
        return hubs.Select(h => new HubRow(h, loads[h.Id], active.GetValueOrDefault(h.Id),
                                           h.HubBrands.Select(x => x.Brand).OrderBy(b => b.Name).ToList())).ToList();
    }

    public async Task<Hub> GetAsync(int id, CancellationToken ct = default) =>
        await _db.Hubs.Include(h => h.HubBrands).Include(h => h.Distances).SingleOrDefaultAsync(h => h.Id == id, ct)
        ?? throw new NotFoundException($"Hub {id} was not found.");

    public async Task<int> CreateAsync(HubInput input, CancellationToken ct = default)
    {
        await ValidateAsync(input, null, ct);
        var hub = new Hub
        {
            Code = input.Code.Trim().ToUpperInvariant(),
            Name = input.Name.Trim(),
            District = input.District.Trim(),
            Address = input.Address.Trim(),
            Capacity = input.Capacity,
            IsActive = true
        };
        ApplyBrandsAndDistances(hub, input);
        _db.Hubs.Add(hub);
        await _db.SaveChangesAsync(ct);
        return hub.Id;
    }

    // A new capacity is used at once by the load, the Quiet Kitchen discount and the 90% protection (BR7, BR8).
    public async Task UpdateAsync(int id, HubInput input, CancellationToken ct = default)
    {
        var hub = await GetAsync(id, ct);
        await ValidateAsync(input, id, ct);
        hub.Code = input.Code.Trim().ToUpperInvariant();
        hub.Name = input.Name.Trim();
        hub.District = input.District.Trim();
        hub.Address = input.Address.Trim();
        hub.Capacity = input.Capacity;
        _db.HubBrands.RemoveRange(hub.HubBrands);
        _db.HubDistances.RemoveRange(hub.Distances);
        hub.HubBrands.Clear();
        hub.Distances.Clear();
        ApplyBrandsAndDistances(hub, input);
        await _db.SaveChangesAsync(ct);
    }

    // Soft-delete: the hub stops taking orders but stays in order history and in R2 (FR24, A-07).
    public async Task DeactivateAsync(int id, CancellationToken ct = default)
    {
        var hub = await GetAsync(id, ct);
        if (!hub.IsActive) return;
        var active = await CountActiveOrdersAsync(id, ct);
        if (active > 0)
            throw new BusinessRuleException("A-07",
                $"{hub.Name} still has {active} active order(s) (Placed to Out for Delivery). Deactivate it when they are finished.",
                $"{hub.Name} còn {active} đơn đang chạy (từ Placed đến Out for Delivery). Hãy tắt bếp khi các đơn này xong.");
        hub.IsActive = false;
        hub.DeactivatedAtUtc = _clock.UtcNow;
        await _db.SaveChangesAsync(ct);
    }

    public async Task ReactivateAsync(int id, CancellationToken ct = default)
    {
        var hub = await GetAsync(id, ct);
        hub.IsActive = true;
        hub.DeactivatedAtUtc = null;
        await _db.SaveChangesAsync(ct);
    }

    public Task<int> CountActiveOrdersAsync(int hubId, CancellationToken ct = default) =>
        _db.Orders.CountAsync(o => o.HubId == hubId && ActiveStatuses.Contains(o.Status), ct);

    private async Task ValidateAsync(HubInput input, int? id, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(input.Code) || string.IsNullOrWhiteSpace(input.Name) || string.IsNullOrWhiteSpace(input.Address))
            throw new BusinessRuleException("FR5", "Code, name and address are required.", "Cần nhập mã, tên và địa chỉ bếp.");
        if (input.Capacity < 1)
            throw new BusinessRuleException("FR5", "Kitchen capacity must be a positive whole number of concurrent orders.", "Sức chứa phải là số nguyên dương (số đơn nấu cùng lúc).");
        var code = input.Code.Trim().ToUpperInvariant();
        if (await _db.Hubs.AnyAsync(h => h.Code == code && h.Id != id, ct))
            throw new BusinessRuleException("FR5", $"Hub code {code} is already used.", $"Mã bếp {code} đã được dùng.");
        if (input.BrandIds.Count == 0)
            throw new BusinessRuleException("FR28", "A hub must operate at least one brand.", "Bếp phải phục vụ ít nhất một thương hiệu.");
        var activeBrands = await _db.Brands.CountAsync(b => input.BrandIds.Contains(b.Id) && b.IsActive, ct);
        if (activeBrands == 0)
            throw new BusinessRuleException("FR28", "A hub must operate at least one active brand.", "Bếp phải phục vụ ít nhất một thương hiệu đang hoạt động.");
        foreach (var (_, km) in input.DistancesKm)
            if (km is < 0 or > 50) throw new BusinessRuleException("BR2", "Distances must be between 0 and 50 km.", "Khoảng cách phải từ 0 đến 50 km.");
    }

    private static void ApplyBrandsAndDistances(Hub hub, HubInput input)
    {
        foreach (var brandId in input.BrandIds.Distinct())
            hub.HubBrands.Add(new HubBrand { BrandId = brandId });
        foreach (var (areaId, km) in input.DistancesKm)
            if (km is not null) hub.Distances.Add(new HubDistance { DeliveryAreaId = areaId, DistanceKm = km.Value });
    }
}
