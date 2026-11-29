using SaigonBite.Business.Common;
using SaigonBite.Data.Entities;

namespace SaigonBite.Business.Payments;

public interface IPaymentStrategyResolver
{
    // Methods of the customer's group (BR13), in a stable display order.
    IReadOnlyList<IPaymentStrategy> AvailableFor(CustomerType customerType);

    // Every registered method; checkout shows the other group's methods locked (BR13).
    IReadOnlyList<IPaymentStrategy> All { get; }

    bool IsCashOnDeliveryAllowed(decimal roundedTotal);

    // The strategy that took a payment, used again for capture and refund.
    IPaymentStrategy Get(PaymentMethod method);

    // Throws when the method belongs to the other group (BR13) or COD is above the limit (BR14).
    IPaymentStrategy Resolve(PaymentMethod method, CustomerType customerType, decimal roundedTotal);
}

public sealed class PaymentStrategyResolver : IPaymentStrategyResolver
{
    public const decimal CashOnDeliveryLimit = 1_000_000m; // BR14

    private readonly IReadOnlyList<IPaymentStrategy> _strategies;

    // Every IPaymentStrategy registered in the DI container arrives here; the resolver needs no change for a new method.
    public PaymentStrategyResolver(IEnumerable<IPaymentStrategy> strategies) =>
        _strategies = strategies.OrderBy(s => s.Group is null ? 1 : 0).ThenBy(s => (int)s.Method).ToList();

    public IReadOnlyList<IPaymentStrategy> All => _strategies;

    public IReadOnlyList<IPaymentStrategy> AvailableFor(CustomerType customerType) =>
        _strategies.Where(s => s.Group is null || s.Group == customerType).ToList();

    public bool IsCashOnDeliveryAllowed(decimal roundedTotal) => roundedTotal <= CashOnDeliveryLimit;

    public IPaymentStrategy Get(PaymentMethod method) =>
        _strategies.FirstOrDefault(s => s.Method == method)
        ?? throw new InvalidOperationException($"No payment strategy is registered for {method}.");

    public IPaymentStrategy Resolve(PaymentMethod method, CustomerType customerType, decimal roundedTotal)
    {
        var strategy = _strategies.FirstOrDefault(s => s.Method == method)
            ?? throw new BusinessRuleException("BR13", $"Payment method {method} is not available.", $"Phương thức {method} hiện không dùng được.");

        if (strategy.Group is not null && strategy.Group != customerType)
        {
            var allowed = string.Join(", ", AvailableFor(customerType).Select(s => s.Method));
            throw new BusinessRuleException("BR13",
                $"{method} is not available for a {(customerType == CustomerType.Local ? "Local Customer" : "Foreign Tourist")}. Choose one of: {allowed}.",
                $"{method} không dành cho {(customerType == CustomerType.Local ? "khách nội địa" : "khách du lịch")}. Hãy chọn: {allowed}.");
        }

        if (method == PaymentMethod.CashOnDelivery && !IsCashOnDeliveryAllowed(roundedTotal))
            throw new BusinessRuleException("BR14", $"Cash on Delivery is only possible up to {CashOnDeliveryLimit:N0} VND.", $"Chỉ trả tiền mặt (COD) cho đơn đến {CashOnDeliveryLimit:N0}đ.");

        return strategy;
    }
}
