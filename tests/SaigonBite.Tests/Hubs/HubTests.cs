using Microsoft.EntityFrameworkCore;
using SaigonBite.Business.Common;
using SaigonBite.Business.Hubs;
using SaigonBite.Data.Entities;
using SaigonBite.Tests.Support;

namespace SaigonBite.Tests.Hubs;

// UC2 Manage Hubs & Capacity (owner 524H0169): load (BR8, A-06), create/update validation (FR5), soft-delete (A-07).
public class HubTests
{
    private static readonly FixedClock Clock = new(new DateTime(2026, 11, 30, 15, 0, 0));

    [Theory(DisplayName = "H-01 BR7/BR8 load bands: Quiet below 30%, Full from 90%, compared unrounded (A-06)")]
    [InlineData(8, 27, LoadBand.Quiet)]     // 29.6%
    [InlineData(3, 10, LoadBand.Normal)]    // 30%
    [InlineData(26, 29, LoadBand.Normal)]   // 89.66%: would be 90% if rounded
    [InlineData(9, 10, LoadBand.Full)]      // 90%
    [InlineData(23, 25, LoadBand.Full)]     // 92%
    public void Bands(int active, int capacity, LoadBand band) =>
        Assert.Equal(band, HubLoadService.BandOf(HubLoadService.Compute(active, capacity)));

    [Fact(DisplayName = "H-02 BR8 only Confirmed and Preparing orders count; a Placed order does not")]
    public async Task LoadCountsConfirmedAndPreparing()
    {
        using var t = new TestDb(Clock);
        var td = t.Hub("TD");
        t.FillHub("TD", 4);
        t.Db.Orders.Add(new Order { Code = "PLACED-1", Customer = t.Local, HubId = td.Id, Status = OrderStatus.Placed, DeliveryAddress = "-" });
        t.Db.Orders.Add(new Order { Code = "DONE-1", Customer = t.Local, HubId = td.Id, Status = OrderStatus.Delivered, DeliveryAddress = "-" });
        await t.Db.SaveChangesAsync();
        var load = await new HubLoadService(t.Db).GetAsync(td.Id);
        Assert.Equal((4, 20, 0.20m), (load.ActiveOrders, load.Capacity, load.Load));
    }

    [Fact(DisplayName = "H-03 A-04 alternatives: active hubs below 90% within 8 km, excluding the full one")]
    public async Task Alternatives()
    {
        using var t = new TestDb(Clock);
        t.FillHub("D1", 23);
        var area = t.Area("Landmark 81");
        var alt = await new HubLoadService(t.Db).AlternativesAsync(area.Id, t.Hub("D1").Id);
        Assert.Equal(new[] { "BT", "TD" }, alt.Select(a => a.Hub.Code));   // Q7 is 9.5 km away, GV is inactive
    }

    private static HubInput Input(int capacity = 12, string code = "NB") => new()
    {
        Code = code, Name = "Hub NB · Nhà Bè", District = "Nhà Bè", Address = "12 Nguyễn Hữu Thọ", Capacity = capacity,
        BrandIds = new List<int> { 1, 2 }, DistancesKm = new Dictionary<int, decimal?> { [1] = 6.5m }
    };

    [Fact(DisplayName = "H-04 UC2 Create: a new hub is active and offered with its brands and distances")]
    public async Task Create()
    {
        using var t = new TestDb(Clock);
        var svc = new HubService(t.Db, new HubLoadService(t.Db), Clock);
        var id = await svc.CreateAsync(Input());
        var hub = await t.Db.Hubs.Include(h => h.HubBrands).Include(h => h.Distances).SingleAsync(h => h.Id == id);
        Assert.True(hub.IsActive);
        Assert.Equal(2, hub.HubBrands.Count);
        Assert.Equal(6.5m, hub.Distances.Single().DistanceKm);
    }

    [Theory(DisplayName = "H-05 UC2 E1 / FR5: capacity must be a positive whole number")]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task CapacityMustBePositive(int capacity)
    {
        using var t = new TestDb(Clock);
        var svc = new HubService(t.Db, new HubLoadService(t.Db), Clock);
        Assert.Equal("FR5", (await Assert.ThrowsAsync<BusinessRuleException>(() => svc.CreateAsync(Input(capacity)))).RuleId);
    }

    [Fact(DisplayName = "H-06 UC2 FR28: a hub needs at least one brand")]
    public async Task NeedsBrand()
    {
        using var t = new TestDb(Clock);
        var svc = new HubService(t.Db, new HubLoadService(t.Db), Clock);
        var input = Input();
        input.BrandIds.Clear();
        Assert.Equal("FR28", (await Assert.ThrowsAsync<BusinessRuleException>(() => svc.CreateAsync(input))).RuleId);
    }

    [Fact(DisplayName = "H-07 UC2 Update / A1: a lower capacity raises the load at once and can make the hub Full")]
    public async Task UpdateCapacity()
    {
        using var t = new TestDb(Clock);
        t.FillHub("TD", 4);
        var svc = new HubService(t.Db, new HubLoadService(t.Db), Clock);
        var td = t.Hub("TD");
        var input = Input(4, "TD");
        input.BrandIds = td.HubBrands.Select(b => b.BrandId).ToList();
        await svc.UpdateAsync(td.Id, input);
        var load = await new HubLoadService(t.Db).GetAsync(td.Id);
        Assert.Equal(LoadBand.Full, load.Band);
        Assert.False(load.CanAccept);
    }

    [Fact(DisplayName = "H-08 UC2 Delete / A-07: a hub with active orders cannot be deactivated")]
    public async Task DeactivateBlocked()
    {
        using var t = new TestDb(Clock);
        t.FillHub("TD", 2);
        var svc = new HubService(t.Db, new HubLoadService(t.Db), Clock);
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => svc.DeactivateAsync(t.Hub("TD").Id));
        Assert.Equal("A-07", ex.RuleId);
        Assert.True(t.Hub("TD").IsActive);
    }

    [Fact(DisplayName = "H-09 UC2 Delete / FR24: deactivation is a soft-delete; the hub row stays")]
    public async Task DeactivateSoft()
    {
        using var t = new TestDb(Clock);
        var svc = new HubService(t.Db, new HubLoadService(t.Db), Clock);
        var bt = t.Hub("BT");
        await svc.DeactivateAsync(bt.Id);
        var hub = await t.Db.Hubs.SingleAsync(h => h.Id == bt.Id);
        Assert.False(hub.IsActive);
        Assert.NotNull(hub.DeactivatedAtUtc);
        var area = t.Area("Landmark 81");
        Assert.DoesNotContain(await new HubLoadService(t.Db).HubsForAreaAsync(area.Id), o => o.Hub.Code == "BT");
    }
}
