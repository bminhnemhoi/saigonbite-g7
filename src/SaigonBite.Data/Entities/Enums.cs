namespace SaigonBite.Data.Entities;

public enum UserRole
{
    Customer = 1,
    KitchenStaff = 2,
    Shipper = 3,
    Admin = 4
}

public enum CustomerType
{
    Local = 1,
    Tourist = 2
}

// Section C of the specification. Delivered, Cancelled and Failed are terminal.
public enum OrderStatus
{
    Placed = 1,
    Confirmed = 2,
    Preparing = 3,
    Ready = 4,
    OutForDelivery = 5,
    Delivered = 6,
    Cancelled = 7,
    Failed = 8
}

public enum PaymentMethod
{
    MoMo = 1,
    VnPay = 2,
    CashOnDelivery = 3,
    ApplePay = 4,
    PayPal = 5,

    // Week 5 Change Request: new payment method for Local Customers. Stored as text, so no migration is needed.
    ZaloPay = 6
}

public enum PaymentStatus
{
    Pending = 1,
    ApprovalRequired = 2,
    Paid = 3,
    Failed = 4,
    Refunded = 5,
    RefundPending = 6
}

public enum VoucherType
{
    Percent = 1,
    Fixed = 2
}
