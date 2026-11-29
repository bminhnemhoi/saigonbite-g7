using SaigonBite.Data.Entities;

namespace SaigonBite.Business.Payments;

// MoMo, VNPay and Apple Pay are simulated (Tier 4 needs one live sandbox, which is PayPal).
// Each payment gets a provider-like reference so receipts and reports look the same as a live method.
internal static class SimulatedReference
{
    public static string New(string prefix) => $"{prefix}-SIM-{Guid.NewGuid():N}"[..(prefix.Length + 15)].ToUpperInvariant();
}

public sealed class MoMoStrategy : IPaymentStrategy
{
    public PaymentMethod Method => PaymentMethod.MoMo;
    public CustomerType? Group => CustomerType.Local;

    public Task<PaymentResult> PayAsync(Order order, PaymentContext context, CancellationToken ct = default) =>
        Task.FromResult(new PaymentResult(PaymentStatus.Paid, SimulatedReference.New("MOMO")));

    public Task<PaymentResult> RefundAsync(Payment payment, CancellationToken ct = default) =>
        Task.FromResult(new PaymentResult(PaymentStatus.Refunded, SimulatedReference.New("MOMORF")));
}

public sealed class VnPayStrategy : IPaymentStrategy
{
    public PaymentMethod Method => PaymentMethod.VnPay;
    public CustomerType? Group => CustomerType.Local;

    public Task<PaymentResult> PayAsync(Order order, PaymentContext context, CancellationToken ct = default) =>
        Task.FromResult(new PaymentResult(PaymentStatus.Paid, SimulatedReference.New("VNPAY")));

    public Task<PaymentResult> RefundAsync(Payment payment, CancellationToken ct = default) =>
        Task.FromResult(new PaymentResult(PaymentStatus.Refunded, SimulatedReference.New("VNPAYRF")));
}

public sealed class ApplePayStrategy : IPaymentStrategy
{
    public PaymentMethod Method => PaymentMethod.ApplePay;
    public CustomerType? Group => CustomerType.Tourist;

    public Task<PaymentResult> PayAsync(Order order, PaymentContext context, CancellationToken ct = default) =>
        Task.FromResult(new PaymentResult(PaymentStatus.Paid, SimulatedReference.New("APPLE")));

    public Task<PaymentResult> RefundAsync(Payment payment, CancellationToken ct = default) =>
        Task.FromResult(new PaymentResult(PaymentStatus.Refunded, SimulatedReference.New("APPLERF")));
}

// COD stays Pending until the shipper confirms the cash (BR14). Nothing to refund before that.
public sealed class CashOnDeliveryStrategy : IPaymentStrategy
{
    public PaymentMethod Method => PaymentMethod.CashOnDelivery;
    public CustomerType? Group => null;

    public Task<PaymentResult> PayAsync(Order order, PaymentContext context, CancellationToken ct = default) =>
        Task.FromResult(new PaymentResult(PaymentStatus.Pending));

    public Task<PaymentResult> RefundAsync(Payment payment, CancellationToken ct = default) =>
        Task.FromResult(new PaymentResult(PaymentStatus.Refunded, "COD-CASH-RETURNED"));
}
