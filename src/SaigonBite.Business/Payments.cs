namespace SaigonBite.Business;

public sealed record PaymentRecord(
    PaymentMethod Method, PaymentStatus Status, string? ExternalOrderId = null, string? CaptureId = null,
    Uri? ApprovalUrl = null, decimal? SandboxUsd = null, string? RefundId = null);

public interface IPaymentStrategy
{
    PaymentMethod Method { get; }
    Task<PaymentRecord> StartAsync(Guid operation, decimal total, Uri? returnUrl, Uri? cancelUrl, CancellationToken ct);
    Task<PaymentRecord> RefundAsync(Guid operation, PaymentRecord payment, CancellationToken ct);
}

public abstract class SimulatedPayment : IPaymentStrategy
{
    public abstract PaymentMethod Method { get; }
    protected virtual PaymentStatus InitialStatus => PaymentStatus.Paid;

    public Task<PaymentRecord> StartAsync(Guid operation, decimal total, Uri? returnUrl, Uri? cancelUrl, CancellationToken ct)
        => Task.FromResult(new PaymentRecord(Method, InitialStatus));

    public Task<PaymentRecord> RefundAsync(Guid operation, PaymentRecord payment, CancellationToken ct)
        => Task.FromResult(payment with { Status = PaymentStatus.Refunded, RefundId = operation.ToString("N") });
}

public sealed class CodPayment : SimulatedPayment
{
    public override PaymentMethod Method => PaymentMethod.Cod;
    protected override PaymentStatus InitialStatus => PaymentStatus.Pending;
}

public sealed class MoMoPayment : SimulatedPayment
{
    public override PaymentMethod Method => PaymentMethod.MoMo;
}

public sealed class VnPayPayment : SimulatedPayment
{
    public override PaymentMethod Method => PaymentMethod.VnPay;
}

public sealed class ApplePayPayment : SimulatedPayment
{
    public override PaymentMethod Method => PaymentMethod.ApplePay;
}
