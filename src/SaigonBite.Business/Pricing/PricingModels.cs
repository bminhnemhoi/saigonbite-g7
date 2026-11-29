using SaigonBite.Data.Entities;

namespace SaigonBite.Business.Pricing;

public sealed record PriceLine(int MenuItemId, string Name, decimal UnitPrice, int Quantity, bool IsAvailable, int BrandId);

public sealed record VoucherInfo(
    string Code, VoucherType Type, decimal Value, decimal? MaxDiscount, decimal MinSubtotal,
    DateOnly ValidFrom, DateOnly ValidTo, bool IsActive);

public sealed class PriceRequest
{
    public IReadOnlyList<PriceLine> Lines { get; init; } = Array.Empty<PriceLine>();

    // Brands the chosen hub operates (BR12).
    public IReadOnlyCollection<int> HubBrandIds { get; init; } = Array.Empty<int>();
    public decimal DistanceKm { get; init; }

    // Snapshot values (BR17): placement time in Vietnam, hub load, heavy-rain flag.
    public DateTime PlacedAtLocal { get; init; }
    public decimal HubLoad { get; init; }
    public bool HeavyRain { get; init; }

    // At most one voucher per order (BR9); the list lets the service reject a second one.
    public IReadOnlyList<VoucherInfo> Vouchers { get; init; } = Array.Empty<VoucherInfo>();
}

public sealed class PriceQuote
{
    public PriceBreakdown Breakdown { get; init; } = new();
    public string? AppliedVoucherCode { get; init; }

    // Set when a voucher was entered but refused (alternate flow A2). The order is priced without it.
    public string? VoucherRejectedReason { get; init; }
    public string? VoucherRejectedReasonVi { get; init; }
}
