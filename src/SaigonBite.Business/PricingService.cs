namespace SaigonBite.Business;

public enum CustomerType { Local, Tourist }
public enum PaymentMethod { Cod, MoMo, VnPay, ApplePay, PayPal }
public enum VoucherType { Percent, Fixed }

public sealed record OrderLine(int ItemId, string Name, string BrandCategory, decimal UnitPrice, int Quantity);
public sealed record PriceSnapshot(DateTimeOffset PlacedAt, decimal HubLoad, bool HeavyRain, decimal DistanceKm)
{
    public DateTimeOffset LocalTime => PlacedAt.ToOffset(TimeSpan.FromHours(7));
}

public sealed record Voucher(
    string Code, VoucherType Type, decimal Amount, decimal? MaximumDiscount, decimal MinimumSubtotal,
    DateOnly StartsOn, DateOnly EndsOn, bool Active);

public sealed record PriceBreakdown(
    decimal Subtotal, decimal QuietDiscount, decimal VoucherDiscount, decimal FoodTotal, decimal DeliveryFee,
    decimal RushFee, decimal RainFee, decimal RawTotal, decimal Total, string? VoucherRejection);

public sealed class OrderRuleException(string rule, string message) : InvalidOperationException(message)
{
    public string Rule { get; } = rule;
}

public static class PricingService
{
    public static PriceBreakdown Quote(
        IReadOnlyList<OrderLine> lines, PriceSnapshot snapshot, Voucher? voucher = null, bool editing = false)
    {
        if (lines.Count is < 1 or > 30 || lines.Any(line => line.Quantity is < 1 or > 20 || line.UnitPrice < 0))
            throw new OrderRuleException("BR12", "Provide 1–30 available lines with 1–20 items each.");

        decimal subtotal = lines.Sum(line => line.UnitPrice * line.Quantity);
        if (subtotal < 50_000)
            throw new OrderRuleException("BR1", "The item subtotal must be at least 50,000 VND.");
        if (snapshot.DistanceKm is < 0 or > 8)
            throw new OrderRuleException("BR2", "Delivery distance must be between 0 and 8 km.");
        if (!editing && snapshot.HubLoad >= 0.9m)
            throw new OrderRuleException("BR8", "This kitchen is full. Choose another eligible hub.");

        decimal quiet = snapshot.HubLoad < 0.3m ? subtotal * 0.1m : 0;
        DateOnly date = DateOnly.FromDateTime(snapshot.LocalTime.DateTime);
        string? rejection = VoucherRejection(voucher, date, subtotal);
        decimal discount = voucher is not null && rejection is null ? Discount(voucher, subtotal - quiet) : 0;
        decimal food = subtotal - quiet - discount;
        decimal delivery = subtotal >= 300_000 ? 0 : DeliveryFee(snapshot.DistanceKm);
        TimeSpan time = snapshot.LocalTime.TimeOfDay;
        bool rushHour = (time >= TimeSpan.FromHours(11) && time < TimeSpan.FromHours(13))
            || (time >= TimeSpan.FromHours(17.5) && time < TimeSpan.FromHours(19.5));
        decimal rush = rushHour ? delivery * 0.2m : 0;
        decimal rain = snapshot.HeavyRain ? 10_000 : 0;
        decimal raw = food + delivery + rush + rain;

        return new PriceBreakdown(subtotal, quiet, discount, food, delivery, rush, rain,
            raw, Math.Round(raw / 1000, MidpointRounding.AwayFromZero) * 1000, rejection);
    }

    public static void ValidatePayment(CustomerType customer, PaymentMethod method, decimal total)
    {
        bool eligible = (customer, method) switch
        {
            (CustomerType.Local, PaymentMethod.Cod or PaymentMethod.MoMo or PaymentMethod.VnPay) => true,
            (CustomerType.Tourist, PaymentMethod.Cod or PaymentMethod.ApplePay or PaymentMethod.PayPal) => true,
            _ => false
        };
        if (!eligible)
            throw new OrderRuleException("BR13", "This payment method is unavailable for your account type.");
        if (method == PaymentMethod.Cod && total > 1_000_000)
            throw new OrderRuleException("BR14", "Cash on delivery is limited to 1,000,000 VND.");
    }

    private static decimal DeliveryFee(decimal distance) => distance switch
    {
        <= 2 => 15_000,
        <= 5 => 15_000 + 5_000 * Math.Ceiling(distance - 2),
        _ => 30_000 + 7_000 * Math.Ceiling(distance - 5)
    };

    private static string? VoucherRejection(Voucher? voucher, DateOnly date, decimal subtotal)
    {
        if (voucher is null)
            return null;

        if (!voucher.Active)
            return "The voucher is inactive.";
        if (date < voucher.StartsOn || date > voucher.EndsOn)
            return "The voucher is outside its validity dates.";
        if (subtotal < voucher.MinimumSubtotal)
            return "The order does not meet the voucher minimum.";
        return null;
    }

    private static decimal Discount(Voucher voucher, decimal food)
    {
        decimal discount = voucher.Type == VoucherType.Percent
            ? Math.Min(food * voucher.Amount / 100, voucher.MaximumDiscount ?? food)
            : voucher.Amount;

        return Math.Clamp(discount, 0, food);
    }
}
