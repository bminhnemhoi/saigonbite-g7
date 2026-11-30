using SaigonBite.Data.Entities;

namespace SaigonBite.Business.Payments;

public sealed record PaymentContext(string ReturnUrl, string CancelUrl, string SimulatedApprovalUrl)
{
    public string? ClientIp { get; init; }
    public bool SimulateVnPay { get; init; }
}

public sealed record PaymentResult(
    PaymentStatus Status,
    string? Reference = null,
    string? ApprovalUrl = null,
    string? CaptureId = null,
    decimal? AmountUsd = null,
    string? FailureReason = null);

// Strategy pattern (BR13, NFR2): one interface, one class per payment method.
// A new method is one new class plus one DI registration; no existing payment class is edited.
public interface IPaymentStrategy
{
    PaymentMethod Method { get; }

    // The customer group allowed to use the method; null means both groups (Cash on Delivery).
    CustomerType? Group { get; }

    Task<PaymentResult> PayAsync(Order order, PaymentContext context, CancellationToken ct = default);
    Task<PaymentResult> RefundAsync(Payment payment, CancellationToken ct = default);
}

// Methods where the buyer approves on the provider's site first (PayPal). Capture happens on return.
public interface IApprovalPaymentStrategy : IPaymentStrategy
{
    Task<PaymentResult> CaptureAsync(Payment payment, CancellationToken ct = default);
}
