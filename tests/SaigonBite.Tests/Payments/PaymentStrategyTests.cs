using Microsoft.Extensions.Options;
using SaigonBite.Business.Common;
using SaigonBite.Business.Payments;
using SaigonBite.Business.Payments.PayPal;
using SaigonBite.Data.Entities;

namespace SaigonBite.Tests.Payments;

// BR13 (methods by customer group, Strategy pattern) and BR14 (COD limit).
public class PaymentStrategyTests
{
    private sealed class NoKeysPayPal : IPayPalClient
    {
        public bool IsConfigured => false;
        public Task<PayPalOrder> CreateOrderAsync(string r, decimal a, string ru, string cu, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<PayPalCapture> CaptureOrderAsync(string id, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<string> RefundCaptureAsync(string id, CancellationToken ct = default) => throw new NotSupportedException();
    }

    internal static List<IPaymentStrategy> Registered() => new()
    {
        new MoMoStrategy(), new VnPayStrategy(), new CashOnDeliveryStrategy(), new ApplePayStrategy(),
        new PayPalSandboxStrategy(new NoKeysPayPal(), Options.Create(new PayPalOptions()))
    };

    private readonly PaymentStrategyResolver _resolver = new(Registered());

    [Fact(DisplayName = "PS-01 BR13 Local Customer is offered MoMo, VNPay and COD")]
    public void LocalMethods() =>
        Assert.Equal(new[] { PaymentMethod.MoMo, PaymentMethod.VnPay, PaymentMethod.CashOnDelivery },
                     _resolver.AvailableFor(CustomerType.Local).Select(s => s.Method));

    [Fact(DisplayName = "PS-02 BR13 Foreign Tourist is offered Apple Pay, PayPal and COD")]
    public void TouristMethods() =>
        Assert.Equal(new[] { PaymentMethod.ApplePay, PaymentMethod.PayPal, PaymentMethod.CashOnDelivery },
                     _resolver.AvailableFor(CustomerType.Tourist).Select(s => s.Method));

    [Fact(DisplayName = "T-59 BR13 EP: a Local Customer cannot pay with Apple Pay")]
    public void T59() => Assert.Equal("BR13",
        Assert.Throws<BusinessRuleException>(() => _resolver.Resolve(PaymentMethod.ApplePay, CustomerType.Local, 205_000)).RuleId);

    [Fact(DisplayName = "T-60 BR13 EP: a Foreign Tourist cannot pay with MoMo")]
    public void T60() => Assert.Equal("BR13",
        Assert.Throws<BusinessRuleException>(() => _resolver.Resolve(PaymentMethod.MoMo, CustomerType.Tourist, 269_000)).RuleId);

    [Theory(DisplayName = "T-49, T-50 BR14 BVA: COD is allowed up to 1,000,000")]
    [InlineData(999_000)]
    [InlineData(1_000_000)]
    public void T49_T50(int total) =>
        Assert.IsType<CashOnDeliveryStrategy>(_resolver.Resolve(PaymentMethod.CashOnDelivery, CustomerType.Local, total));

    [Fact(DisplayName = "T-51 BR14 BVA: COD is refused at 1,001,000")]
    public void T51() => Assert.Equal("BR14",
        Assert.Throws<BusinessRuleException>(() => _resolver.Resolve(PaymentMethod.CashOnDelivery, CustomerType.Tourist, 1_001_000)).RuleId);

    [Fact(DisplayName = "PS-03 BR14 COD stays Pending until the shipper confirms the cash")]
    public async Task CodPending() =>
        Assert.Equal(PaymentStatus.Pending, (await new CashOnDeliveryStrategy().PayAsync(new Order(), new PaymentContext("", "", ""))).Status);

    [Fact(DisplayName = "PS-04 FR36 PayPal returns ApprovalRequired with the approval link (simulated without keys)")]
    public async Task PayPalNeedsApproval()
    {
        var paypal = (PayPalSandboxStrategy)Registered().Last();
        var order = new Order { Code = "SB-26-00009", Price = new PriceBreakdown { Total = 269_000 } };
        var r = await paypal.PayAsync(order, new PaymentContext("https://x/return", "https://x/cancel", "/checkout/paypal/simulate?orderId=9"));
        Assert.Equal(PaymentStatus.ApprovalRequired, r.Status);
        Assert.Equal(10.21m, r.AmountUsd);
        Assert.Equal("/checkout/paypal/simulate?orderId=9", r.ApprovalUrl);
    }

    [Fact(DisplayName = "PS-05 BR16 an online payment is refunded in full")]
    public async Task Refund() =>
        Assert.Equal(PaymentStatus.Refunded, (await new MoMoStrategy().RefundAsync(new Payment { Amount = 205_000 })).Status);

    [Fact(DisplayName = "PS-06 NFR2 the resolver needs no change for a new strategy: it receives every registered one")]
    public void ResolverIsOpenForExtension()
    {
        var resolver = new PaymentStrategyResolver(Registered().Take(3));
        Assert.Equal(3, resolver.AvailableFor(CustomerType.Local).Count);
    }
}
