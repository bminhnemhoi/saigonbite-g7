using SaigonBite.Business.Common;
using SaigonBite.Business.Pricing;
using SaigonBite.Data.Entities;

namespace SaigonBite.Tests.Pricing;

// EP and BVA on every numeric threshold of BR1-BR12 (Team Workbook, Test Cases T-01 to T-55).
// Default request: one valid line, 3.0 km, 15:00 (no rush), load 50% (no Quiet Kitchen), no rain, no voucher.
public class PricingServiceTests
{
    private readonly PricingService _pricing = new();
    private static readonly DateTime Afternoon = new(2026, 11, 30, 15, 0, 0);

    private static PriceRequest Request(decimal subtotal = 100_000m, decimal km = 3.0m, DateTime? at = null, decimal load = 0.50m,
                                        bool rain = false, VoucherInfo[]? vouchers = null, IReadOnlyList<PriceLine>? lines = null) => new()
    {
        Lines = lines ?? new[] { new PriceLine(1, "Item", subtotal, 1, true, 1) },
        HubBrandIds = new[] { 1 },
        DistanceKm = km,
        PlacedAtLocal = at ?? Afternoon,
        HubLoad = load,
        HeavyRain = rain,
        Vouchers = vouchers ?? Array.Empty<VoucherInfo>()
    };

    private static VoucherInfo TenPercent(bool active = true, DateOnly? to = null) =>
        new("WELCOME10", VoucherType.Percent, 10, 30_000, 100_000, new DateOnly(2026, 11, 1), to ?? new DateOnly(2026, 12, 31), active);

    private static string RuleOf(Action act) => Assert.Throws<BusinessRuleException>(act).RuleId;

    // Boundary values are written as text so the test names show them exactly (2.01, not 2.0099999999999998).
    private static decimal D(string s) => decimal.Parse(s, System.Globalization.CultureInfo.InvariantCulture);

    // ---- BR1 minimum order ----
    [Fact(DisplayName = "T-01 BR1 BVA: S = 49,999 is rejected")]
    public void T01() => Assert.Equal("BR1", RuleOf(() => _pricing.Quote(Request(49_999))));

    [Fact(DisplayName = "T-02 BR1 BVA: S = 50,000 passes")]
    public void T02() => Assert.Equal(50_000, _pricing.Quote(Request(50_000)).Breakdown.Subtotal);

    [Fact(DisplayName = "T-03 BR1 BVA: S = 50,001 passes")]
    public void T03() => Assert.Equal(50_001, _pricing.Quote(Request(50_001)).Breakdown.Subtotal);

    // ---- BR2 coverage ----
    [Fact(DisplayName = "T-04 BR2 BVA: 7.99 km passes")]
    public void T04() => Assert.NotNull(_pricing.Quote(Request(km: 7.99m)));

    [Fact(DisplayName = "T-05 BR2 BVA: 8.00 km passes")]
    public void T05() => Assert.NotNull(_pricing.Quote(Request(km: 8.00m)));

    [Fact(DisplayName = "T-06 BR2 BVA: 8.01 km is rejected")]
    public void T06() => Assert.Equal("BR2", RuleOf(() => _pricing.Quote(Request(km: 8.01m))));

    // ---- BR3 delivery fee tiers ----
    [Theory(DisplayName = "T-07..T-13 BR3 BVA: delivery fee at every tier boundary")]
    [InlineData("2.00", 15_000)]   // T-07
    [InlineData("2.01", 20_000)]   // T-08
    [InlineData("3.00", 20_000)]   // T-09
    [InlineData("3.01", 25_000)]   // T-10
    [InlineData("5.00", 30_000)]   // T-11
    [InlineData("5.01", 37_000)]   // T-12
    [InlineData("8.00", 51_000)]   // T-13
    public void T07_T13(string km, int fee) => Assert.Equal(fee, _pricing.Quote(Request(km: D(km))).Breakdown.DeliveryFee);

    // ---- BR4 rush hour, D = 15,000 at 2.0 km ----
    [Theory(DisplayName = "T-14..T-21 BR4 BVA: rush-hour windows [11:00, 13:00) and [17:30, 19:30)")]
    [InlineData(10, 59, 0)]      // T-14
    [InlineData(11, 0, 3_000)]   // T-15
    [InlineData(12, 59, 3_000)]  // T-16
    [InlineData(13, 0, 0)]       // T-17
    [InlineData(17, 29, 0)]      // T-18
    [InlineData(17, 30, 3_000)]  // T-19
    [InlineData(19, 29, 3_000)]  // T-20
    [InlineData(19, 30, 0)]      // T-21
    public void T14_T21(int h, int m, int surcharge) =>
        Assert.Equal(surcharge, _pricing.Quote(Request(km: 2.0m, at: new DateTime(2026, 11, 30, h, m, 0))).Breakdown.RushHourSurcharge);

    // ---- BR6 free delivery (rush hour and rain on) ----
    [Fact(DisplayName = "T-22 BR6 BVA: S = 299,999 pays D and R; R2 = 10,000")]
    public void T22()
    {
        var p = _pricing.Quote(Request(299_999, km: 2.0m, at: new DateTime(2026, 11, 30, 12, 0, 0), rain: true)).Breakdown;
        Assert.Equal((15_000m, 3_000m, 10_000m), (p.DeliveryFee, p.RushHourSurcharge, p.RainSurcharge));
    }

    [Theory(DisplayName = "T-23, T-24 BR6 BVA: S >= 300,000 waives D and R; R2 still applies")]
    [InlineData(300_000)]
    [InlineData(300_001)]
    public void T23_T24(int s)
    {
        var p = _pricing.Quote(Request(s, km: 2.0m, at: new DateTime(2026, 11, 30, 12, 0, 0), rain: true)).Breakdown;
        Assert.Equal((0m, 0m, 10_000m), (p.DeliveryFee, p.RushHourSurcharge, p.RainSurcharge));
    }

    // ---- BR7 Quiet Kitchen ----
    [Theory(DisplayName = "T-25..T-27 BR7 BVA: Q = 10% of S only below 30% load")]
    [InlineData("0.29", 10_000)]   // T-25
    [InlineData("0.30", 0)]        // T-26
    [InlineData("0.31", 0)]        // T-27
    public void T25_T27(string load, int q) =>
        Assert.Equal(q, _pricing.Quote(Request(100_000, load: D(load))).Breakdown.QuietKitchenDiscount);

    [Fact(DisplayName = "PR-01 BR7 A-06: 29.6% is still below 30% because the load is not rounded")]
    public void QuietKitchenUnrounded() =>
        Assert.Equal(10_000, _pricing.Quote(Request(100_000, load: 8m / 27m)).Breakdown.QuietKitchenDiscount);

    // ---- BR8 hub protection ----
    [Theory(DisplayName = "T-28, T-29 BR8 BVA: 89% and 89.5% are accepted")]
    [InlineData("0.89")]
    [InlineData("0.895")]
    public void T28_T29(string load) => Assert.NotNull(_pricing.Quote(Request(load: D(load))));

    [Theory(DisplayName = "T-30, T-31 BR8 BVA: 90% and 91% refuse the order")]
    [InlineData("0.90")]
    [InlineData("0.91")]
    public void T30_T31(string load) => Assert.Equal("BR8", RuleOf(() => _pricing.Quote(Request(load: D(load)))));

    [Fact(DisplayName = "PR-02 BR8 A-06: 26/29 = 89.66% is accepted (it would be refused if rounded to 90%)")]
    public void FullHubUnrounded() => Assert.NotNull(_pricing.Quote(Request(load: 26m / 29m)));

    // ---- BR9 vouchers: 10%, cap 30,000, minimum subtotal 100,000 ----
    [Fact(DisplayName = "T-32 BR9 BVA: S = 99,999 is below the voucher minimum; voucher refused")]
    public void T32()
    {
        var q = _pricing.Quote(Request(99_999, vouchers: new[] { TenPercent() }));
        Assert.Equal(0, q.Breakdown.VoucherDiscount);
        Assert.NotNull(q.VoucherRejectedReason);
        Assert.NotNull(q.VoucherRejectedReasonVi);
    }

    [Theory(DisplayName = "T-33..T-37 BR9 BVA: V = 10% of (S - Q), capped at 30,000, no intermediate rounding")]
    [InlineData(100_000, "10000")]      // T-33
    [InlineData(100_001, "10000.1")]    // T-34
    [InlineData(299_990, "29999")]      // T-35
    [InlineData(300_000, "30000")]      // T-36
    [InlineData(300_010, "30000")]      // T-37
    public void T33_T37(int s, string v) =>
        Assert.Equal(D(v), _pricing.Quote(Request(s, vouchers: new[] { TenPercent() })).Breakdown.VoucherDiscount);

    [Fact(DisplayName = "T-54 BR9 EP: a FIXED voucher never exceeds S - Q (V = 90,000, F = 0)")]
    public void T54()
    {
        var fixedVoucher = new VoucherInfo("BIG", VoucherType.Fixed, 120_000, null, 0, new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31), true);
        var p = _pricing.Quote(Request(100_000, load: 0.2m, vouchers: new[] { fixedVoucher })).Breakdown;
        Assert.Equal((10_000m, 90_000m, 0m), (p.QuietKitchenDiscount, p.VoucherDiscount, p.FoodTotal));
    }

    [Fact(DisplayName = "T-55 BR9 EP: an inactive voucher is refused")]
    public void T55Inactive() => Assert.NotNull(_pricing.Quote(Request(vouchers: new[] { TenPercent(active: false) })).VoucherRejectedReason);

    [Fact(DisplayName = "T-55 BR9 EP: an expired voucher is refused (dates inclusive, A-05)")]
    public void T55Expired() =>
        Assert.NotNull(_pricing.Quote(Request(vouchers: new[] { TenPercent(to: new DateOnly(2026, 11, 29)) })).VoucherRejectedReason);

    [Fact(DisplayName = "T-55 BR9 EP: a second voucher is refused")]
    public void T55Second() => Assert.Equal("BR9", RuleOf(() => _pricing.Quote(Request(vouchers: new[] { TenPercent(), TenPercent() }))));

    [Fact(DisplayName = "PR-03 BR9 A-05: a voucher is still valid on its last day")]
    public void VoucherLastDay() =>
        Assert.Null(_pricing.Quote(Request(vouchers: new[] { TenPercent(to: new DateOnly(2026, 11, 30)) })).VoucherRejectedReason);

    // ---- BR11 rounding once ----
    [Theory(DisplayName = "T-38..T-40 BR11 BVA: round the raw total once to the nearest 1,000, half up")]
    [InlineData(64_499, 64_000)]
    [InlineData(64_500, 65_000)]
    [InlineData(64_501, 65_000)]
    public void T38_T40(int raw, int total) => Assert.Equal(total, PricingService.RoundTotal(raw));

    // ---- BR12 order lines ----
    [Theory(DisplayName = "T-41..T-44 BR12 BVA: quantity per line 1-20")]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(20, true)]
    [InlineData(21, false)]
    public void T41_T44(int qty, bool ok)
    {
        var req = Request(lines: new[] { new PriceLine(1, "Item", 60_000, qty, true, 1) });
        if (ok) Assert.NotNull(_pricing.Quote(req));
        else Assert.Equal("BR12", RuleOf(() => _pricing.Quote(req)));
    }

    [Theory(DisplayName = "T-45..T-48 BR12 BVA: 1-30 lines per order")]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(30, true)]
    [InlineData(31, false)]
    public void T45_T48(int count, bool ok)
    {
        var lines = Enumerable.Range(1, count).Select(i => new PriceLine(i, $"Item {i}", 60_000, 1, true, 1)).ToList();
        var req = Request(lines: lines);
        if (ok) Assert.NotNull(_pricing.Quote(req));
        else Assert.Equal("BR12", RuleOf(() => _pricing.Quote(req)));
    }

    [Fact(DisplayName = "PR-04 BR12 EP: an item marked not available is refused")]
    public void UnavailableItem() =>
        Assert.Equal("BR12", RuleOf(() => _pricing.Quote(Request(lines: new[] { new PriceLine(1, "Bún chả", 65_000, 1, false, 1) }))));

    [Fact(DisplayName = "PR-05 BR12 EP: an item of a brand the hub does not operate is refused")]
    public void ForeignBrand() =>
        Assert.Equal("BR12", RuleOf(() => _pricing.Quote(Request(lines: new[] { new PriceLine(1, "Poke", 100_000, 1, true, 99) }))));

    // ---- BR5 snapshot and the worked examples ----
    [Fact(DisplayName = "T-52 BR5 EP: rain off gives R2 = 0, rain on gives R2 = 10,000")]
    public void T52()
    {
        Assert.Equal(0, _pricing.Quote(Request(rain: false)).Breakdown.RainSurcharge);
        Assert.Equal(10_000, _pricing.Quote(Request(rain: true)).Breakdown.RainSurcharge);
    }

    [Fact(DisplayName = "T-53 BR7, BR9, BR10, BR11: specification example D = 205,000")]
    public void T53()
    {
        var p = _pricing.Quote(Request(200_000, km: 3.2m, load: 0.20m)).Breakdown;
        Assert.Equal((200_000m, 20_000m, 0m, 180_000m, 25_000m, 0m, 0m, 205_000m, 205_000m),
                     (p.Subtotal, p.QuietKitchenDiscount, p.VoucherDiscount, p.FoodTotal, p.DeliveryFee, p.RushHourSurcharge, p.RainSurcharge, p.RawTotal, p.Total));
    }

    [Fact(DisplayName = "PR-06 BR10 order: tourist example 269,000 (voucher on S - Q, D and R waived, rain added)")]
    public void TouristExample()
    {
        var p = _pricing.Quote(Request(320_000, km: 2.4m, at: new DateTime(2026, 11, 30, 18, 10, 0), load: 0.20m, rain: true,
                                       vouchers: new[] { TenPercent() })).Breakdown;
        Assert.Equal((32_000m, 28_800m, 0m, 0m, 10_000m, 269_200m, 269_000m),
                     (p.QuietKitchenDiscount, p.VoucherDiscount, p.DeliveryFee, p.RushHourSurcharge, p.RainSurcharge, p.RawTotal, p.Total));
    }

    [Fact(DisplayName = "PR-07 NFR1: pricing 30 lines takes well under 1.5 seconds")]
    public void Performance()
    {
        var lines = Enumerable.Range(1, 30).Select(i => new PriceLine(i, $"Item {i}", 35_000, 20, true, 1)).ToList();
        var sw = System.Diagnostics.Stopwatch.StartNew();
        for (var i = 0; i < 1_000; i++) _pricing.Quote(Request(lines: lines, vouchers: new[] { TenPercent() }));
        Assert.True(sw.Elapsed.TotalSeconds < 1.5, $"1,000 quotes took {sw.Elapsed.TotalMilliseconds:0} ms");
    }
}
