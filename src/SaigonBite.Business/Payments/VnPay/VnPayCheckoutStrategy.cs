using SaigonBite.Data.Entities;

namespace SaigonBite.Business.Payments.VnPay;

public sealed class VnPayCheckoutStrategy(VnPaySandbox sandbox) : IPaymentStrategy
{
    private readonly VnPayStrategy _simulation = new();

    public PaymentMethod Method => PaymentMethod.VnPay;
    public CustomerType? Group => CustomerType.Local;
    public bool IsSandboxEnabled => sandbox.IsConfigured;

    public Task<PaymentResult> PayAsync(Order order, PaymentContext context, CancellationToken ct = default) =>
        IsSandboxEnabled && !context.SimulateVnPay
            ? Task.FromResult(sandbox.Start(order, context.ClientIp))
            : _simulation.PayAsync(order, context, ct);

    public Task<PaymentResult> RefundAsync(Payment payment, CancellationToken ct = default) =>
        payment.ProviderReference?.StartsWith("VNPAY-SIM-", StringComparison.Ordinal) == true
            ? _simulation.RefundAsync(payment, ct)
            : sandbox.RefundAsync(payment, ct);
}
