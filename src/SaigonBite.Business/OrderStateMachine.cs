namespace SaigonBite.Business;

public enum OrderStatus { Placed, Confirmed, Preparing, Ready, OutForDelivery, Delivered, Cancelled, Failed }
public enum OrderRole { Customer, Kitchen, Shipper, Admin }
public enum PaymentStatus { Pending, Paid, Refunded, Voided }

public sealed record OrderActor(string Id, OrderRole Role, int? HubId = null);
public sealed record StatusEntry(OrderStatus Status, string ActorId, DateTimeOffset At, string? Reason);

public static class OrderStateMachine
{
    public static StatusEntry Start(OrderActor actor, DateTimeOffset now)
    {
        if (actor.Role != OrderRole.Customer)
            throw new UnauthorizedAccessException("Only customers can place orders.");
        return new StatusEntry(OrderStatus.Placed, actor.Id, now, null);
    }

    public static bool CanRead(OrderActor actor, string customerId, int hubId, string? shipperId) => actor.Role switch
    {
        OrderRole.Customer => actor.Id == customerId,
        OrderRole.Kitchen => actor.HubId == hubId,
        OrderRole.Shipper => actor.Id == shipperId,
        OrderRole.Admin => true,
        _ => false
    };

    public static StatusEntry Transition(
        OrderStatus current, OrderStatus next, OrderActor actor, string customerId, int hubId, string? shipperId,
        PaymentMethod payment, PaymentStatus paymentStatus, DateTimeOffset now, bool cashCollected, string? reason)
    {
        if (!CanRead(actor, customerId, hubId, shipperId))
            throw new UnauthorizedAccessException("You do not have access to this order.");

        bool allowed = (current, next, actor.Role) switch
        {
            (OrderStatus.Placed, OrderStatus.Confirmed, OrderRole.Kitchen)
                => payment == PaymentMethod.Cod || paymentStatus == PaymentStatus.Paid,
            (OrderStatus.Confirmed, OrderStatus.Preparing, OrderRole.Kitchen) => true,
            (OrderStatus.Preparing, OrderStatus.Ready, OrderRole.Kitchen) => true,
            (OrderStatus.Ready, OrderStatus.OutForDelivery, OrderRole.Shipper) => true,
            (OrderStatus.OutForDelivery, OrderStatus.Delivered, OrderRole.Shipper)
                => payment != PaymentMethod.Cod || cashCollected,
            (OrderStatus.OutForDelivery, OrderStatus.Failed, OrderRole.Shipper) => !string.IsNullOrWhiteSpace(reason),
            (OrderStatus.Placed or OrderStatus.Confirmed, OrderStatus.Cancelled, OrderRole.Customer) => true,
            (OrderStatus.Placed, OrderStatus.Cancelled, OrderRole.Kitchen) => !string.IsNullOrWhiteSpace(reason),
            (OrderStatus.Confirmed, OrderStatus.Cancelled, OrderRole.Admin) => true,
            _ => false
        };

        if (!allowed)
            throw new OrderRuleException("BR15", "This transition is unavailable or its required conditions were not met.");

        return new StatusEntry(next, actor.Id, now, reason?.Trim());
    }
}
