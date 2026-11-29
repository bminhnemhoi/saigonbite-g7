namespace SaigonBite.Data.Entities;

// One schema for every account (BR18). EF Core maps the hierarchy table-per-type:
// Users -> Customers -> LocalCustomerProfiles / TouristProfiles.
public class User
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public string? Email { get; set; }
    public string PasswordHash { get; set; } = "";
    public UserRole Role { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; }

    // Kitchen staff belong to one hub.
    public int? HubId { get; set; }
    public Hub? Hub { get; set; }
}

public abstract class Customer : User
{
    public abstract CustomerType CustomerType { get; }
    public string PreferredLanguage { get; set; } = "vi";

    // Simulated OTP / e-mail code (assumption A-03: 5 minutes, at most 5 wrong attempts).
    public bool IsVerified { get; set; }
    public string? VerificationCodeHash { get; set; }
    public DateTime? VerificationExpiresUtc { get; set; }
    public int VerificationAttempts { get; set; }
}

public class LocalCustomer : Customer
{
    public override CustomerType CustomerType => CustomerType.Local;
    public string PhoneNumber { get; set; } = "";
}

public class ForeignTourist : Customer
{
    public override CustomerType CustomerType => CustomerType.Tourist;
    public string PassportNumber { get; set; } = "";
    public string Nationality { get; set; } = "";
}
