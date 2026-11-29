using Microsoft.Extensions.Options;
using SaigonBite.Data.Entities;

namespace SaigonBite.Business.Payments.PayPal;

// The only class that talks to PayPal (FR36). Create -> buyer approves on PayPal -> capture on return; refund on cancel.
// Without sandbox credentials it falls back to a clearly labelled local approval page, so the rest of the flow can still be shown.
public sealed class PayPalSandboxStrategy : IApprovalPaymentStrategy
{
    private readonly IPayPalClient _client;
    private readonly PayPalOptions _options;

    public PayPalSandboxStrategy(IPayPalClient client, IOptions<PayPalOptions> options)
    {
        _client = client;
        _options = options.Value;
    }

    public PaymentMethod Method => PaymentMethod.PayPal;
    public CustomerType? Group => CustomerType.Tourist;
    public bool IsLive => _client.IsConfigured;

    public decimal ToUsd(decimal vnd) => Math.Round(vnd / _options.VndPerUsd, 2, MidpointRounding.AwayFromZero);

    public async Task<PaymentResult> PayAsync(Order order, PaymentContext context, CancellationToken ct = default)
    {
        var usd = ToUsd(order.Price.Total);
        if (!_client.IsConfigured)
            return new PaymentResult(PaymentStatus.ApprovalRequired, $"SIM-{order.Code}", context.SimulatedApprovalUrl, AmountUsd: usd);

        try
        {
            var created = await _client.CreateOrderAsync(order.Code, usd, context.ReturnUrl, context.CancelUrl, ct);
            if (created.ApproveUrl is null)
                return new PaymentResult(PaymentStatus.Failed, created.Id, FailureReason: "PayPal did not return an approval link.");
            return new PaymentResult(PaymentStatus.ApprovalRequired, created.Id, created.ApproveUrl, AmountUsd: usd);
        }
        catch (Exception ex) when (ex is PayPalException or HttpRequestException or TaskCanceledException)
        {
            return new PaymentResult(PaymentStatus.Failed, FailureReason: ex.Message);
        }
    }

    public async Task<PaymentResult> CaptureAsync(Payment payment, CancellationToken ct = default)
    {
        if (!_client.IsConfigured || payment.ProviderReference is null || payment.ProviderReference.StartsWith("SIM-"))
            return new PaymentResult(PaymentStatus.Paid, payment.ProviderReference, CaptureId: $"SIMCAP{Guid.NewGuid():N}"[..20].ToUpperInvariant());

        try
        {
            var capture = await _client.CaptureOrderAsync(payment.ProviderReference, ct);
            return capture.Status == "COMPLETED"
                ? new PaymentResult(PaymentStatus.Paid, payment.ProviderReference, CaptureId: capture.CaptureId)
                : new PaymentResult(PaymentStatus.Failed, payment.ProviderReference, FailureReason: $"PayPal capture status {capture.Status}.");
        }
        catch (Exception ex) when (ex is PayPalException or HttpRequestException or TaskCanceledException)
        {
            return new PaymentResult(PaymentStatus.Failed, payment.ProviderReference, FailureReason: ex.Message);
        }
    }

    public async Task<PaymentResult> RefundAsync(Payment payment, CancellationToken ct = default)
    {
        if (!_client.IsConfigured || payment.CaptureId is null || payment.CaptureId.StartsWith("SIMCAP"))
            return new PaymentResult(PaymentStatus.Refunded, $"SIMREF{Guid.NewGuid():N}"[..20].ToUpperInvariant());

        var refundId = await _client.RefundCaptureAsync(payment.CaptureId, ct);
        return new PaymentResult(PaymentStatus.Refunded, refundId);
    }
}
