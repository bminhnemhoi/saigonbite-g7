using SaigonBite.Business;

namespace SaigonBite.Tests;

public sealed class PricingTests
{
    private static PriceSnapshot Snapshot(decimal distance, decimal load = 0.3m, int hour = 10, bool rain = false)
        => new(new DateTimeOffset(2026, 11, 29, hour, 0, 0, TimeSpan.FromHours(7)), load, rain, distance);

    private static OrderLine[] Lines(decimal subtotal, int quantity = 1)
        => [new OrderLine(1, "Phở", "Bếp Việt", subtotal, quantity)];

    [Theory]
    [InlineData(2, 15000)]
    [InlineData(2.01, 20000)]
    [InlineData(5, 30000)]
    [InlineData(5.01, 37000)]
    [InlineData(8, 51000)]
    public void DistanceBands(decimal distance, decimal fee)
        => Assert.Equal(fee, PricingService.Quote(Lines(100_000), Snapshot(distance)).DeliveryFee);

    [Theory]
    [InlineData(0.299, 10000)]
    [InlineData(0.30, 0)]
    [InlineData(0.899, 0)]
    public void UsesExactLoad(decimal load, decimal discount)
        => Assert.Equal(discount, PricingService.Quote(Lines(100_000), Snapshot(2, load)).QuietDiscount);

    [Theory]
    [InlineData(10, 0)]
    [InlineData(11, 3000)]
    [InlineData(12, 3000)]
    [InlineData(13, 0)]
    [InlineData(18, 3000)]
    [InlineData(20, 0)]
    public void RushHours(int hour, decimal fee)
        => Assert.Equal(fee, PricingService.Quote(Lines(100_000), Snapshot(2, hour: hour)).RushFee);

    [Fact]
    public void RejectsBelowMinimumBeyondRadiusAtCapacityOrInvalidQuantity()
    {
        Assert.Equal("BR1", Assert.Throws<OrderRuleException>(() => PricingService.Quote(Lines(49_999), Snapshot(2))).Rule);
        Assert.Equal("BR2", Assert.Throws<OrderRuleException>(() => PricingService.Quote(Lines(50_000), Snapshot(8.01m))).Rule);
        Assert.Equal("BR8", Assert.Throws<OrderRuleException>(() => PricingService.Quote(Lines(50_000), Snapshot(2, .90m))).Rule);
        Assert.Equal("BR12", Assert.Throws<OrderRuleException>(() => PricingService.Quote(Lines(50_000, 21), Snapshot(2))).Rule);
    }

    [Fact]
    public void DiscountsPrecedeFeesAndRoundingHappensOnce()
    {
        DateOnly day = new(2026, 11, 29);
        Voucher voucher = new("TEST", VoucherType.Percent, 20, 29_500, 50_000, day, day, true);
        PriceBreakdown price = PricingService.Quote(Lines(200_000), Snapshot(2, .29m, 11, true), voucher);
        Assert.Equal(20_000, price.QuietDiscount);
        Assert.Equal(29_500, price.VoucherDiscount);
        Assert.Equal(178_500, price.RawTotal);
        Assert.Equal(179_000, price.Total);
        Assert.Null(price.VoucherRejection);
    }

    [Fact]
    public void FreeDeliveryDoesNotWaiveRain()
    {
        PriceBreakdown price = PricingService.Quote(Lines(300_000), Snapshot(8, hour: 11, rain: true));
        Assert.Equal(0, price.DeliveryFee);
        Assert.Equal(0, price.RushFee);
        Assert.Equal(310_000, price.Total);
    }

    [Fact]
    public void CodAndCustomerPaymentBoundaries()
    {
        PricingService.ValidatePayment(CustomerType.Local, PaymentMethod.Cod, 1_000_000);
        Assert.Equal("BR14", Assert.Throws<OrderRuleException>(() =>
            PricingService.ValidatePayment(CustomerType.Tourist, PaymentMethod.Cod, 1_001_000)).Rule);
        Assert.Equal("BR13", Assert.Throws<OrderRuleException>(() =>
            PricingService.ValidatePayment(CustomerType.Local, PaymentMethod.PayPal, 50_000)).Rule);
    }
}
