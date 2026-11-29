using SaigonBite.Business.Common;
using SaigonBite.Business.Payments;
using SaigonBite.Data.Entities;

namespace SaigonBite.Tests.Payments;

// Week 5 Change Request: ZaloPay for Local Customers. Only a new class and one registration were added.
public class ChangeRequestTests
{
    private readonly PaymentStrategyResolver _resolver =
        new(PaymentStrategyTests.Registered().Append(new ZaloPayStrategy()));

    [Fact(DisplayName = "CR-01 ZaloPay is offered to Local Customers next to MoMo, VNPay and COD")]
    public void OfferedToLocals() =>
        Assert.Contains(PaymentMethod.ZaloPay, _resolver.AvailableFor(CustomerType.Local).Select(s => s.Method));

    [Fact(DisplayName = "CR-02 ZaloPay is not offered to Foreign Tourists (BR13)")]
    public void NotForTourists()
    {
        Assert.DoesNotContain(PaymentMethod.ZaloPay, _resolver.AvailableFor(CustomerType.Tourist).Select(s => s.Method));
        Assert.Equal("BR13", Assert.Throws<BusinessRuleException>(() => _resolver.Resolve(PaymentMethod.ZaloPay, CustomerType.Tourist, 269_000)).RuleId);
    }

    [Fact(DisplayName = "CR-03 ZaloPay pays and refunds like the other wallets")]
    public async Task PaysAndRefunds()
    {
        var s = _resolver.Resolve(PaymentMethod.ZaloPay, CustomerType.Local, 205_000);
        Assert.Equal(PaymentStatus.Paid, (await s.PayAsync(new Order(), new PaymentContext("", "", ""))).Status);
        Assert.Equal(PaymentStatus.Refunded, (await s.RefundAsync(new Payment())).Status);
    }

    [Fact(DisplayName = "CR-04 the existing five strategies still resolve exactly as before")]
    public void ExistingMethodsUnchanged()
    {
        Assert.IsType<MoMoStrategy>(_resolver.Resolve(PaymentMethod.MoMo, CustomerType.Local, 205_000));
        Assert.IsType<VnPayStrategy>(_resolver.Resolve(PaymentMethod.VnPay, CustomerType.Local, 205_000));
        Assert.IsType<CashOnDeliveryStrategy>(_resolver.Resolve(PaymentMethod.CashOnDelivery, CustomerType.Local, 205_000));
        Assert.IsType<ApplePayStrategy>(_resolver.Resolve(PaymentMethod.ApplePay, CustomerType.Tourist, 269_000));
        Assert.Equal(PaymentMethod.PayPal, _resolver.Resolve(PaymentMethod.PayPal, CustomerType.Tourist, 269_000).Method);
    }
}
