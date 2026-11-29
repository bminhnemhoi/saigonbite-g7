using SaigonBite.Business.Common;
using SaigonBite.Data.Entities;

namespace SaigonBite.Business.Orders;

public sealed record TransitionProblem(string En, string Vi);

public interface IOrderStateMachine
{
    // First history row (null -> Placed), written in the same transaction as the order.
    void Start(Order order, Actor actor);

    // Applies one allowed transition and appends history; any other move throws InvalidTransitionException (BR15).
    void Transition(Order order, OrderStatus to, Actor actor, string? note = null);

    // Null when allowed, otherwise the reason. Views use AllowedNext to decide which buttons to show.
    TransitionProblem? Check(Order order, OrderStatus to, Actor actor, string? note = null);

    IReadOnlyList<OrderStatus> AllowedNext(Order order, Actor actor);
}

// Section C of the specification as a table. Views only hide buttons; this class decides.
public sealed class OrderStateMachine : IOrderStateMachine
{
    private sealed record Rule(OrderStatus From, OrderStatus To, UserRole[] Roles, Func<Order, Actor, string?, TransitionProblem?> Guard);

    private static readonly Rule[] Rules =
    {
        new(OrderStatus.Placed, OrderStatus.Confirmed, new[] { UserRole.KitchenStaff }, ConfirmGuard),
        new(OrderStatus.Placed, OrderStatus.Cancelled, new[] { UserRole.Customer, UserRole.KitchenStaff }, CancelWhilePlaced),
        new(OrderStatus.Confirmed, OrderStatus.Preparing, new[] { UserRole.KitchenStaff }, OwnHub),
        new(OrderStatus.Confirmed, OrderStatus.Cancelled, new[] { UserRole.Customer, UserRole.Admin }, CustomerOwnsOrder),
        new(OrderStatus.Preparing, OrderStatus.Ready, new[] { UserRole.KitchenStaff }, OwnHub),
        new(OrderStatus.Ready, OrderStatus.OutForDelivery, new[] { UserRole.Shipper }, AssignedShipper),
        new(OrderStatus.OutForDelivery, OrderStatus.Delivered, new[] { UserRole.Shipper }, DeliveredGuard),
        new(OrderStatus.OutForDelivery, OrderStatus.Failed, new[] { UserRole.Shipper }, AssignedShipper),
    };

    public static IReadOnlyList<(OrderStatus From, OrderStatus To, UserRole[] Roles)> Table =>
        Rules.Select(r => (r.From, r.To, r.Roles)).ToList();

    private readonly IClock _clock;
    public OrderStateMachine(IClock clock) => _clock = clock;

    public void Start(Order order, Actor actor)
    {
        order.Status = OrderStatus.Placed;
        Append(order, null, OrderStatus.Placed, actor, null);
    }

    public void Transition(Order order, OrderStatus to, Actor actor, string? note = null)
    {
        var problem = Check(order, to, actor, note);
        if (problem is not null) throw new InvalidTransitionException(problem.En, problem.Vi);
        var from = order.Status;
        order.Status = to;
        Append(order, from, to, actor, note);
    }

    public TransitionProblem? Check(Order order, OrderStatus to, Actor actor, string? note = null)
    {
        var rule = Rules.FirstOrDefault(r => r.From == order.Status && r.To == to);
        if (rule is null)
            return new($"{Label(order.Status)} → {Label(to)} is not an allowed transition.",
                       $"Không được chuyển đơn từ {Label(order.Status)} sang {Label(to)}.");

        // The system actor may only cancel a Placed order whose online payment failed or was abandoned (E3).
        var roleOk = actor.IsSystem
            ? rule.From == OrderStatus.Placed && rule.To == OrderStatus.Cancelled
            : rule.Roles.Contains(actor.Role);
        if (!roleOk)
            return new($"A {actor.Role} cannot move an order from {Label(order.Status)} to {Label(to)}.",
                       $"Vai trò {actor.Role} không được chuyển đơn từ {Label(order.Status)} sang {Label(to)}.");

        return actor.IsSystem ? null : rule.Guard(order, actor, note);
    }

    public IReadOnlyList<OrderStatus> AllowedNext(Order order, Actor actor) =>
        Rules.Where(r => r.From == order.Status && Check(order, r.To, actor, "check") is null)
             .Select(r => r.To).ToList();

    private void Append(Order order, OrderStatus? from, OrderStatus to, Actor actor, string? note)
    {
        var utc = _clock.UtcNow;
        order.History.Add(new OrderStatusHistory
        {
            FromStatus = from,
            ToStatus = to,
            ActorUserId = actor.IsSystem ? null : actor.UserId,
            ActorRole = actor.IsSystem ? null : actor.Role,
            ActorName = actor.Name,
            AtUtc = utc,
            AtLocal = VietnamClock.ToVietnam(utc),
            Note = note
        });
    }

    // ---- guards ----

    private static TransitionProblem? OwnHub(Order o, Actor a, string? _) =>
        a.HubId == o.HubId ? null
        : new("Only kitchen staff of the order's hub can do this.", "Chỉ nhân viên bếp của hub nhận đơn mới được thao tác.");

    // Orders awaiting approval can be cooked only after payment is recorded (FR36).
    private static TransitionProblem? ConfirmGuard(Order o, Actor a, string? note) =>
        OwnHub(o, a, note) ?? (o.Payment?.Status == PaymentStatus.ApprovalRequired
            ? o.PaymentMethod == PaymentMethod.VnPay
                ? new("VNPay is still processing the payment.", "VNPay đang xử lý thanh toán.")
                : new("The PayPal payment has not been approved yet.", "Khách chưa duyệt thanh toán PayPal.")
            : null);

    private static TransitionProblem? CustomerOwnsOrder(Order o, Actor a, string? _) =>
        a.Role == UserRole.Customer && a.UserId != o.CustomerId
            ? new("You can only cancel your own orders.", "Bạn chỉ hủy được đơn của chính mình.")
            : null;

    // Customers cancel their own order; kitchen staff of the hub reject it with a reason (BR16).
    private static TransitionProblem? CancelWhilePlaced(Order o, Actor a, string? note)
    {
        if (o.Payment is { Method: PaymentMethod.VnPay, Status: PaymentStatus.ApprovalRequired })
            return new("Wait for the VNPay payment result before cancelling the order.",
                       "Chờ kết quả thanh toán VNPay trước khi hủy đơn.");
        if (a.Role != UserRole.KitchenStaff) return CustomerOwnsOrder(o, a, note);
        if (a.HubId != o.HubId)
            return new("Only kitchen staff of the order's hub can reject it.", "Chỉ bếp của hub nhận đơn mới được từ chối đơn.");
        if (string.IsNullOrWhiteSpace(note))
            return new("The kitchen must give a reason when it rejects an order (BR16).", "Bếp phải ghi lý do khi từ chối đơn (BR16).");
        return null;
    }

    // A-01: only the shipper the System Admin assigned may move the order on.
    private static TransitionProblem? AssignedShipper(Order o, Actor a, string? _) =>
        o.ShipperId == a.UserId ? null
        : new("Only the shipper assigned to this order can do this (A-01).", "Chỉ shipper được phân công cho đơn này mới được thao tác (A-01).");

    private static TransitionProblem? DeliveredGuard(Order o, Actor a, string? note)
    {
        var assigned = AssignedShipper(o, a, note);
        if (assigned is not null) return assigned;
        if (o.PaymentMethod == PaymentMethod.CashOnDelivery && !o.CashConfirmed)
            return new("Confirm that the cash was collected before marking a COD order Delivered (BR14).",
                       "Hãy xác nhận đã thu tiền mặt trước khi báo giao xong đơn COD (BR14).");
        return null;
    }

    public static string Label(OrderStatus s) => s == OrderStatus.OutForDelivery ? "Out for Delivery" : s.ToString();
}
