using SaigonBite.Data.Entities;

namespace SaigonBite.Business.Payments;

// Week 5 Change Request: ZaloPay for Local Customers.
// Added as one new strategy plus one DI registration. MoMo, VNPay, COD, Apple Pay, PayPal and the resolver are unchanged.
public sealed class ZaloPayStrategy : IPaymentStrategy
{
    public PaymentMethod Method => PaymentMethod.ZaloPay;
    public CustomerType? Group => CustomerType.Local;

    public Task<PaymentResult> PayAsync(Order order, PaymentContext context, CancellationToken ct = default) =>
        Task.FromResult(new PaymentResult(PaymentStatus.Paid, $"ZALOPAY-SIM-{Guid.NewGuid():N}"[..22].ToUpperInvariant()));

    public Task<PaymentResult> RefundAsync(Payment payment, CancellationToken ct = default) =>
        Task.FromResult(new PaymentResult(PaymentStatus.Refunded, $"ZALOPAYRF-SIM-{Guid.NewGuid():N}"[..24].ToUpperInvariant()));
}
