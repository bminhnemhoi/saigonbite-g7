using SaigonBite.Business.Common;
using SaigonBite.Data.Entities;

namespace SaigonBite.Business.Pricing;

public interface IPricingService
{
    // Validates the order (BR1, BR2, BR8, BR12) and prices it in the BR10 order. Throws BusinessRuleException on a rejected order.
    PriceQuote Quote(PriceRequest request);
}

// The only place in the system that computes money (BR1-BR12). Controllers and views never do arithmetic on prices.
// Each threshold is a small public static method so it can be unit-tested on its own boundaries (EP/BVA).
public sealed class PricingService : IPricingService
{
    public const decimal MinimumSubtotal = 50_000m;          // BR1
    public const decimal MaxDistanceKm = Rules.MaxDistanceKm;                 // BR2
    public const decimal FreeDeliveryThreshold = 300_000m;   // BR6
    public const decimal QuietKitchenThreshold = Rules.QuietKitchenThreshold; // BR7
    public const decimal QuietKitchenRate = 0.10m;           // BR7
    public const decimal FullHubThreshold = Rules.FullHubThreshold;           // BR8
    public const decimal RushHourRate = 0.20m;               // BR4
    public const decimal HeavyRainSurcharge = 10_000m;       // BR5
    public const int MaxLines = 30;                          // BR12
    public const int MaxQuantityPerLine = 20;                // BR12

    public PriceQuote Quote(PriceRequest request)
    {
        // Gates: nothing is priced when the order cannot be placed.
        ValidateLines(request.Lines, request.HubBrandIds);                 // BR12
        var s = Subtotal(request.Lines);                                    // BR10 (1)
        ValidateMinimumOrder(s);                                            // BR1
        ValidateDistance(request.DistanceKm);                               // BR2
        ValidateHubLoad(request.HubLoad);                                   // BR8
        ValidateVoucherCount(request.Vouchers.Count);                       // BR9: at most one

        var q = QuietKitchenDiscount(s, request.HubLoad);                   // BR10 (2), BR7

        var voucher = request.Vouchers.FirstOrDefault();                    // BR10 (3), BR9
        decimal v = 0;
        (string En, string Vi)? rejected = null;
        if (voucher is not null)
        {
            rejected = VoucherProblemText(voucher, s, DateOnly.FromDateTime(request.PlacedAtLocal));
            if (rejected is null) v = VoucherDiscount(voucher, s, q);
        }

        var f = s - q - v;                                                  // BR10 (4)
        var waived = IsFreeDelivery(s);                                     // BR6
        var d = waived ? 0 : DeliveryFee(request.DistanceKm);               // BR10 (5), BR3
        var r = waived ? 0 : RushHourSurcharge(d, request.PlacedAtLocal);   // BR10 (6), BR4
        var r2 = RainSurcharge(request.HeavyRain);                          // BR10 (7), BR5
        var raw = f + d + r + r2;                                           // BR10 (8)
        var total = RoundTotal(raw);                                        // BR10 (9), BR11

        return new PriceQuote
        {
            Breakdown = new PriceBreakdown
            {
                Subtotal = s, QuietKitchenDiscount = q, VoucherDiscount = v, FoodTotal = f,
                DeliveryFee = d, RushHourSurcharge = r, RainSurcharge = r2, RawTotal = raw, Total = total
            },
            AppliedVoucherCode = voucher is not null && rejected is null ? voucher.Code : null,
            VoucherRejectedReason = rejected?.En,
            VoucherRejectedReasonVi = rejected?.Vi
        };
    }

    // ---- gates ----

    public static void ValidateLines(IReadOnlyList<PriceLine> lines, IReadOnlyCollection<int> hubBrandIds)
    {
        if (lines.Count < 1) throw new BusinessRuleException("BR12", "The order must contain at least one line.", "Đơn hàng phải có ít nhất một món.");
        if (lines.Count > MaxLines) throw new BusinessRuleException("BR12", $"An order can have at most {MaxLines} lines.", $"Một đơn có tối đa {MaxLines} dòng món.");
        foreach (var line in lines)
        {
            if (line.Quantity < 1 || line.Quantity > MaxQuantityPerLine)
                throw new BusinessRuleException("BR12", $"Quantity of \"{line.Name}\" must be between 1 and {MaxQuantityPerLine}.", $"Số lượng \"{line.Name}\" phải từ 1 đến {MaxQuantityPerLine}.");
            if (!line.IsAvailable)
                throw new BusinessRuleException("BR12", $"\"{line.Name}\" is not available right now.", $"Món \"{line.Name}\" hiện đã hết.");
            if (!hubBrandIds.Contains(line.BrandId))
                throw new BusinessRuleException("BR12", $"\"{line.Name}\" is not served by this hub.", $"Bếp này không phục vụ món \"{line.Name}\".");
        }
    }

    public static void ValidateMinimumOrder(decimal subtotal)
    {
        if (subtotal < MinimumSubtotal)
            throw new BusinessRuleException("BR1", $"The minimum order is {MinimumSubtotal:N0} VND of items.", $"Tiền món tối thiểu là {MinimumSubtotal:N0}đ.");
    }

    public static void ValidateDistance(decimal distanceKm)
    {
        if (distanceKm > MaxDistanceKm)
            throw new BusinessRuleException("BR2", $"The address is {distanceKm:0.0#} km away; SaigonBite delivers up to {MaxDistanceKm:0.0} km.", $"Địa chỉ cách bếp {distanceKm:0.0#} km; SaigonBite chỉ giao trong {MaxDistanceKm:0.0} km.");
    }

    // The load is compared unrounded (A-06): 89.66% still accepts.
    public static void ValidateHubLoad(decimal hubLoad)
    {
        if (hubLoad >= FullHubThreshold)
            throw new BusinessRuleException("BR8", "This kitchen is full right now. Please choose another hub.", "Bếp này đang quá tải. Bạn vui lòng chọn bếp khác.");
    }

    public static void ValidateVoucherCount(int count)
    {
        if (count > 1) throw new BusinessRuleException("BR9", "Only one voucher can be used per order.", "Mỗi đơn chỉ dùng được một mã giảm giá.");
    }

    // ---- BR10 steps ----

    public static decimal Subtotal(IEnumerable<PriceLine> lines) => lines.Sum(l => l.UnitPrice * l.Quantity);

    public static decimal QuietKitchenDiscount(decimal subtotal, decimal hubLoad) =>
        hubLoad < QuietKitchenThreshold ? subtotal * QuietKitchenRate : 0m;

    // Null when the voucher can be used; otherwise the reason it is refused (A2).
    public static string? VoucherProblem(VoucherInfo voucher, decimal subtotal, DateOnly placedOn) =>
        VoucherProblemText(voucher, subtotal, placedOn)?.En;

    // The same reason in English and Vietnamese for the checkout screen (NFR3).
    public static (string En, string Vi)? VoucherProblemText(VoucherInfo voucher, decimal subtotal, DateOnly placedOn)
    {
        if (!voucher.IsActive)
            return ($"Voucher {voucher.Code} is not active.", $"Mã {voucher.Code} đã ngừng áp dụng.");
        if (placedOn < voucher.ValidFrom || placedOn > voucher.ValidTo)
            return ($"Voucher {voucher.Code} is outside its validity dates.", $"Mã {voucher.Code} không còn trong thời hạn áp dụng.");
        if (subtotal < voucher.MinSubtotal)
        {
            var min = voucher.MinSubtotal.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture);
            return ($"Voucher {voucher.Code} needs an item subtotal of at least {min} VND.",
                    $"Mã {voucher.Code} cần tạm tính từ {min.Replace(',', '.')}đ trở lên.");
        }
        return null;
    }

    // PERCENT: p% of (S - Q), capped by the maximum discount. FIXED: the amount, never more than (S - Q). No rounding here.
    public static decimal VoucherDiscount(VoucherInfo voucher, decimal subtotal, decimal quietDiscount)
    {
        var basis = subtotal - quietDiscount;
        if (voucher.Type == VoucherType.Percent)
        {
            var v = basis * voucher.Value / 100m;
            return voucher.MaxDiscount is { } cap ? Math.Min(v, cap) : v;
        }
        return Math.Min(voucher.Value, basis);
    }

    public static bool IsFreeDelivery(decimal subtotal) => subtotal >= FreeDeliveryThreshold;

    // Up to 2.0 km: 15,000. Up to 5.0 km: 15,000 + 5,000 per started km above 2. Up to 8.0 km: 30,000 + 7,000 per started km above 5.
    public static decimal DeliveryFee(decimal distanceKm)
    {
        if (distanceKm <= 2.0m) return 15_000m;
        if (distanceKm <= 5.0m) return 15_000m + 5_000m * Math.Ceiling(distanceKm - 2.0m);
        return 30_000m + 7_000m * Math.Ceiling(distanceKm - 5.0m);
    }

    // [11:00, 13:00) and [17:30, 19:30): start inclusive, end exclusive.
    public static bool IsRushHour(DateTime placedAtLocal)
    {
        var t = placedAtLocal.TimeOfDay;
        return (t >= new TimeSpan(11, 0, 0) && t < new TimeSpan(13, 0, 0))
            || (t >= new TimeSpan(17, 30, 0) && t < new TimeSpan(19, 30, 0));
    }

    public static decimal RushHourSurcharge(decimal deliveryFee, DateTime placedAtLocal) =>
        IsRushHour(placedAtLocal) ? deliveryFee * RushHourRate : 0m;

    public static decimal RainSurcharge(bool heavyRain) => heavyRain ? HeavyRainSurcharge : 0m;

    // Once, at the end, to the nearest 1,000 with half rounding up: 64,500 -> 65,000.
    public static decimal RoundTotal(decimal rawTotal) =>
        Math.Round(rawTotal / 1000m, MidpointRounding.AwayFromZero) * 1000m;
}
