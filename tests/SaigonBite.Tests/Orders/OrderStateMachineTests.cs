using SaigonBite.Business.Common;
using SaigonBite.Business.Orders;
using SaigonBite.Data.Entities;

namespace SaigonBite.Tests.Orders;

// BR15: the 8 allowed transitions of Section C succeed and write history; S-01..S-15, T-57 and T-58 are rejected.
public class OrderStateMachineTests
{
    private const int Hub = 3, OtherHub = 1, CustomerId = 50, ShipperId = 70;
    private readonly OrderStateMachine _sm = new(new FixedClock(new DateTime(2026, 11, 30, 15, 0, 0)));

    private static readonly Actor Customer = new(CustomerId, UserRole.Customer, "Trần Minh Anh");
    private static readonly Actor OtherCustomer = new(51, UserRole.Customer, "Someone else");
    private static readonly Actor Kitchen = new(10, UserRole.KitchenStaff, "Lê Thị Thu", Hub);
    private static readonly Actor OtherKitchen = new(11, UserRole.KitchenStaff, "Võ Minh Khoa", OtherHub);
    private static readonly Actor Shipper = new(ShipperId, UserRole.Shipper, "Phạm Văn An");
    private static readonly Actor OtherShipper = new(71, UserRole.Shipper, "Trần Quốc Bình");
    private static readonly Actor Admin = new(1, UserRole.Admin, "Admin");

    private static Order OrderIn(OrderStatus status, PaymentMethod method = PaymentMethod.CashOnDelivery, int? shipper = ShipperId, bool cash = false) => new()
    {
        Id = 1, Code = "SB-26-00001", HubId = Hub, CustomerId = CustomerId, Status = status, PaymentMethod = method,
        ShipperId = shipper, CashConfirmed = cash, Payment = new Payment { Method = method, Status = PaymentStatus.Pending }
    };

    // ---- allowed (8) ----
    public static TheoryData<OrderStatus, OrderStatus, string, string?> Allowed => new()
    {
        { OrderStatus.Placed, OrderStatus.Confirmed, "kitchen", null },
        { OrderStatus.Placed, OrderStatus.Cancelled, "customer", null },
        { OrderStatus.Placed, OrderStatus.Cancelled, "kitchen", "Out of rice" },
        { OrderStatus.Confirmed, OrderStatus.Preparing, "kitchen", null },
        { OrderStatus.Confirmed, OrderStatus.Cancelled, "customer", null },
        { OrderStatus.Confirmed, OrderStatus.Cancelled, "admin", null },
        { OrderStatus.Preparing, OrderStatus.Ready, "kitchen", null },
        { OrderStatus.Ready, OrderStatus.OutForDelivery, "shipper", null },
        { OrderStatus.OutForDelivery, OrderStatus.Failed, "shipper", "Customer unreachable" },
    };

    private static Actor Who(string who) => who switch { "kitchen" => Kitchen, "customer" => Customer, "admin" => Admin, _ => Shipper };

    [Theory(DisplayName = "SM-01 BR15 allowed transition succeeds and appends one history row")]
    [MemberData(nameof(Allowed))]
    public void AllowedTransitions(OrderStatus from, OrderStatus to, string who, string? note)
    {
        var order = OrderIn(from);
        _sm.Transition(order, to, Who(who), note);
        Assert.Equal(to, order.Status);
        var h = Assert.Single(order.History);
        Assert.Equal((from, to), (h.FromStatus!.Value, h.ToStatus));
    }

    [Fact(DisplayName = "SM-02 BR15/BR14 Out for Delivery -> Delivered after the cash is confirmed")]
    public void DeliveredWithCash()
    {
        var order = OrderIn(OrderStatus.OutForDelivery, cash: true);
        _sm.Transition(order, OrderStatus.Delivered, Shipper);
        Assert.Equal(OrderStatus.Delivered, order.Status);
    }

    [Fact(DisplayName = "SM-03 BR15 Start writes the first history row (null -> Placed)")]
    public void StartWritesPlaced()
    {
        var order = new Order { CustomerId = CustomerId, HubId = Hub };
        _sm.Start(order, Customer);
        var h = Assert.Single(order.History);
        Assert.Null(h.FromStatus);
        Assert.Equal(OrderStatus.Placed, h.ToStatus);
        Assert.Equal(new DateTime(2026, 11, 30, 15, 0, 0), h.AtLocal);
    }

    // ---- invalid (S-01..S-15 in the Team Workbook) ----
    public static TheoryData<string, OrderStatus, OrderStatus, string, string?> Invalid => new()
    {
        { "S-01", OrderStatus.Delivered, OrderStatus.Preparing, "kitchen", null },
        { "S-02", OrderStatus.Cancelled, OrderStatus.Confirmed, "kitchen", null },
        { "S-03", OrderStatus.Preparing, OrderStatus.Cancelled, "customer", null },
        { "S-04", OrderStatus.Ready, OrderStatus.Delivered, "shipper", null },
        { "S-05", OrderStatus.Placed, OrderStatus.Ready, "kitchen", null },
        { "S-06", OrderStatus.Placed, OrderStatus.Preparing, "kitchen", null },
        { "S-07", OrderStatus.Confirmed, OrderStatus.Ready, "kitchen", null },
        { "S-08", OrderStatus.OutForDelivery, OrderStatus.Cancelled, "customer", null },
        { "S-09", OrderStatus.Failed, OrderStatus.OutForDelivery, "shipper", null },
        { "S-10", OrderStatus.Delivered, OrderStatus.Cancelled, "customer", null },
        { "S-11", OrderStatus.Placed, OrderStatus.Confirmed, "otherKitchen", null },
        { "S-12", OrderStatus.Confirmed, OrderStatus.Preparing, "shipper", null },
        { "S-13", OrderStatus.Placed, OrderStatus.Cancelled, "kitchen", null },
        { "S-14", OrderStatus.Preparing, OrderStatus.OutForDelivery, "shipper", null },
        { "S-15", OrderStatus.Confirmed, OrderStatus.Cancelled, "kitchen", null },
    };

    [Theory(DisplayName = "BR15 invalid transition is rejected and the order is unchanged")]
    [MemberData(nameof(Invalid))]
    public void InvalidTransitions(string id, OrderStatus from, OrderStatus to, string who, string? note)
    {
        var order = OrderIn(from);
        var actor = who == "otherKitchen" ? OtherKitchen : Who(who);
        var ex = Assert.Throws<InvalidTransitionException>(() => _sm.Transition(order, to, actor, note));
        Assert.Equal("BR15", ex.RuleId);
        Assert.Equal(from, order.Status);
        Assert.Empty(order.History);
        Assert.StartsWith("S-", id);
    }

    [Fact(DisplayName = "T-57 BR15/A-01: a shipper who is not assigned cannot pick up a Ready order")]
    public void T57()
    {
        var order = OrderIn(OrderStatus.Ready, shipper: ShipperId);
        Assert.Throws<InvalidTransitionException>(() => _sm.Transition(order, OrderStatus.OutForDelivery, OtherShipper));
        Assert.Equal(OrderStatus.Ready, order.Status);
    }

    [Fact(DisplayName = "T-58 BR14: a COD order cannot become Delivered before the cash is confirmed")]
    public void T58()
    {
        var order = OrderIn(OrderStatus.OutForDelivery, cash: false);
        Assert.Throws<InvalidTransitionException>(() => _sm.Transition(order, OrderStatus.Delivered, Shipper));
        Assert.Equal(OrderStatus.OutForDelivery, order.Status);
    }

    [Fact(DisplayName = "SM-04 FR35: a customer cannot cancel another customer's order")]
    public void OtherCustomerCannotCancel() =>
        Assert.Throws<InvalidTransitionException>(() => _sm.Transition(OrderIn(OrderStatus.Placed), OrderStatus.Cancelled, OtherCustomer));

    [Fact(DisplayName = "SM-05 FR36: the kitchen cannot confirm a PayPal order that is still waiting for approval")]
    public void PayPalNotApproved()
    {
        var order = OrderIn(OrderStatus.Placed, PaymentMethod.PayPal);
        order.Payment!.Status = PaymentStatus.ApprovalRequired;
        Assert.Throws<InvalidTransitionException>(() => _sm.Transition(order, OrderStatus.Confirmed, Kitchen));
    }

    [Fact(DisplayName = "SM-06 BR15 terminal states have no next transition")]
    public void TerminalStates()
    {
        foreach (var s in new[] { OrderStatus.Delivered, OrderStatus.Cancelled, OrderStatus.Failed })
            foreach (var actor in new[] { Customer, Kitchen, Shipper, Admin })
                Assert.Empty(_sm.AllowedNext(OrderIn(s, cash: true), actor));
    }

    [Fact(DisplayName = "SM-07 BR15 the transition table has exactly the 8 moves of Section C")]
    public void TableMatchesSpecification() => Assert.Equal(8, OrderStateMachine.Table.Count);
}
