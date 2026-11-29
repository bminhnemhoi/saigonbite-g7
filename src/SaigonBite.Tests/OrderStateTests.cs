using SaigonBite.Business;

namespace SaigonBite.Tests;

public sealed class OrderStateTests
{
    private static readonly DateTimeOffset Timestamp = new(2026, 11, 29, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void DeliveryRequiresCashAndAssignedShipper()
    {
        OrderActor shipper = new("shipper", OrderRole.Shipper);
        Assert.Throws<OrderRuleException>(() => Move(OrderStatus.OutForDelivery, OrderStatus.Delivered, shipper));
        Assert.Equal(OrderStatus.Delivered, Move(OrderStatus.OutForDelivery, OrderStatus.Delivered, shipper, true).Status);
        Assert.Throws<UnauthorizedAccessException>(() => Move(OrderStatus.Ready, OrderStatus.OutForDelivery, shipper with { Id = "other" }));
    }

    [Fact]
    public void KitchenMustGiveRejectionReasonAndCannotSkipStates()
    {
        OrderActor kitchen = new("kitchen", OrderRole.Kitchen, 1);
        Assert.Throws<OrderRuleException>(() => Move(OrderStatus.Placed, OrderStatus.Cancelled, kitchen));
        Assert.Throws<OrderRuleException>(() => Move(OrderStatus.Placed, OrderStatus.Ready, kitchen));
        Assert.Equal("Sold out", Move(OrderStatus.Placed, OrderStatus.Cancelled, kitchen, reason: "Sold out").Reason);
    }

    private static StatusEntry Move(OrderStatus from, OrderStatus to, OrderActor actor, bool cash = false, string? reason = null)
        => OrderStateMachine.Transition(from, to, actor, "customer", 1, "shipper", PaymentMethod.Cod,
            PaymentStatus.Pending, Timestamp, cash, reason);
}
