using System.Net.Mail;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SaigonBite.Business.Common;
using SaigonBite.Data;
using SaigonBite.Data.Entities;

namespace SaigonBite.Business.Accounts;

public sealed record RegistrationResult(int UserId, string SimulatedCode);

public sealed record SignedInUser(int Id, string Name, UserRole Role, CustomerType? CustomerType, int? HubId, string Language);

public sealed class UnverifiedAccountException : BusinessRuleException
{
    public UnverifiedAccountException(int userId) : base("A-03", "Please verify your account with the code we sent.", "Vui lòng xác minh tài khoản bằng mã đã gửi.") => UserId = userId;
    public int UserId { get; }
}

public interface IAccountService
{
    Task<RegistrationResult> RegisterLocalAsync(string fullName, string phone, string password, CancellationToken ct = default);
    Task<RegistrationResult> RegisterTouristAsync(string fullName, string passport, string nationality, string email, string password, CancellationToken ct = default);
    Task<RegistrationResult> ResendCodeAsync(int userId, CancellationToken ct = default);
    Task<SignedInUser> VerifyAsync(int userId, string code, CancellationToken ct = default);
    Task<SignedInUser> SignInAsync(string identifier, string password, CancellationToken ct = default);
    Task<Customer?> FindCustomerAsync(int userId, CancellationToken ct = default);
    Task<IReadOnlyList<User>> ListUsersAsync(UserRole? role, CancellationToken ct = default);
    Task SetActiveAsync(int userId, bool active, Actor admin, CancellationToken ct = default);
    Task SetLanguageAsync(int userId, string language, CancellationToken ct = default);
}

// Registration rules (BR18) and sign-in for every role. Passwords: ASP.NET Core Identity PasswordHasher (PBKDF2, salted).
public sealed class AccountService : IAccountService
{
    public static readonly Regex VietnamesePhone = new(@"^0(3|5|7|8|9)\d{8}$", RegexOptions.Compiled);
    public static readonly Regex Passport = new(@"^[A-Za-z0-9]{6,9}$", RegexOptions.Compiled);
    public const int MinPasswordLength = 8;
    public static readonly TimeSpan CodeLifetime = TimeSpan.FromMinutes(5); // A-03
    public const int MaxCodeAttempts = 5;                                  // A-03

    private readonly SaigonBiteDbContext _db;
    private readonly IClock _clock;
    private readonly PasswordHasher<User> _hasher = new();

    public AccountService(SaigonBiteDbContext db, IClock clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<RegistrationResult> RegisterLocalAsync(string fullName, string phone, string password, CancellationToken ct = default)
    {
        phone = (phone ?? "").Trim().Replace(" ", "");
        RequireName(fullName);
        if (!VietnamesePhone.IsMatch(phone))
            throw new BusinessRuleException("BR18", "Enter a Vietnamese mobile number of 10 digits starting with 03, 05, 07, 08 or 09.", "Số điện thoại phải có 10 chữ số, bắt đầu bằng 03, 05, 07, 08 hoặc 09.");
        RequirePassword(password);
        if (await _db.LocalCustomers.AnyAsync(c => c.PhoneNumber == phone, ct))
            throw new BusinessRuleException("BR18", "This phone number is already registered.", "Số điện thoại này đã được đăng ký.");

        var user = new LocalCustomer
        {
            FullName = fullName.Trim(), PhoneNumber = phone, Role = UserRole.Customer,
            PreferredLanguage = "vi", CreatedAtUtc = _clock.UtcNow
        };
        user.PasswordHash = _hasher.HashPassword(user, password);
        var code = IssueCode(user);
        _db.LocalCustomers.Add(user);
        await _db.SaveChangesAsync(ct);
        return new RegistrationResult(user.Id, code);
    }

    public async Task<RegistrationResult> RegisterTouristAsync(string fullName, string passport, string nationality, string email, string password, CancellationToken ct = default)
    {
        passport = (passport ?? "").Trim().ToUpperInvariant();
        email = (email ?? "").Trim().ToLowerInvariant();
        RequireName(fullName);
        if (!Passport.IsMatch(passport))
            throw new BusinessRuleException("BR18", "Passport number must have 6 to 9 letters or digits.", "Số hộ chiếu gồm 6 đến 9 chữ cái hoặc chữ số.");
        if (string.IsNullOrWhiteSpace(nationality))
            throw new BusinessRuleException("BR18", "Nationality is required.", "Vui lòng nhập quốc tịch.");
        if (!IsEmail(email))
            throw new BusinessRuleException("BR18", "Enter a valid e-mail address.", "E-mail không hợp lệ.");
        RequirePassword(password);
        if (await _db.ForeignTourists.AnyAsync(t => t.PassportNumber == passport, ct))
            throw new BusinessRuleException("BR18", "This passport number is already registered.", "Số hộ chiếu này đã được đăng ký.");
        if (await _db.Users.AnyAsync(u => u.Email == email, ct))
            throw new BusinessRuleException("BR18", "This e-mail address is already registered.", "E-mail này đã được đăng ký.");

        var user = new ForeignTourist
        {
            FullName = fullName.Trim(), PassportNumber = passport, Nationality = nationality.Trim(), Email = email,
            Role = UserRole.Customer, PreferredLanguage = "en", CreatedAtUtc = _clock.UtcNow
        };
        user.PasswordHash = _hasher.HashPassword(user, password);
        var code = IssueCode(user);
        _db.ForeignTourists.Add(user);
        await _db.SaveChangesAsync(ct);
        return new RegistrationResult(user.Id, code);
    }

    public async Task<RegistrationResult> ResendCodeAsync(int userId, CancellationToken ct = default)
    {
        var customer = await _db.Customers.SingleOrDefaultAsync(c => c.Id == userId, ct)
            ?? throw new NotFoundException("Account not found.");
        var code = IssueCode(customer);
        await _db.SaveChangesAsync(ct);
        return new RegistrationResult(userId, code);
    }

    public async Task<SignedInUser> VerifyAsync(int userId, string code, CancellationToken ct = default)
    {
        var customer = await _db.Customers.SingleOrDefaultAsync(c => c.Id == userId, ct)
            ?? throw new NotFoundException("Account not found.");
        if (customer.IsVerified) return ToSignedIn(customer);
        if (customer.VerificationAttempts >= MaxCodeAttempts)
            throw new BusinessRuleException("A-03", "Too many wrong codes. Ask for a new code.", "Nhập sai quá 5 lần. Hãy lấy mã mới.");
        if (customer.VerificationExpiresUtc is null || _clock.UtcNow > customer.VerificationExpiresUtc)
            throw new BusinessRuleException("A-03", "The code has expired. Ask for a new code.", "Mã đã hết hạn. Hãy lấy mã mới.");

        var ok = customer.VerificationCodeHash is not null &&
                 _hasher.VerifyHashedPassword(customer, customer.VerificationCodeHash, (code ?? "").Trim()) != PasswordVerificationResult.Failed;
        if (!ok)
        {
            customer.VerificationAttempts++;
            await _db.SaveChangesAsync(ct);
            throw new BusinessRuleException("A-03", $"Wrong code. {MaxCodeAttempts - customer.VerificationAttempts} attempt(s) left.", $"Mã chưa đúng. Còn {MaxCodeAttempts - customer.VerificationAttempts} lần thử.");
        }
        customer.IsVerified = true;
        customer.VerificationCodeHash = null;
        customer.VerificationExpiresUtc = null;
        customer.VerificationAttempts = 0;
        await _db.SaveChangesAsync(ct);
        return ToSignedIn(customer);
    }

    // Local customers sign in with their phone number, everyone else with their e-mail.
    public async Task<SignedInUser> SignInAsync(string identifier, string password, CancellationToken ct = default)
    {
        identifier = (identifier ?? "").Trim();
        User? user = identifier.All(char.IsDigit)
            ? await _db.LocalCustomers.SingleOrDefaultAsync(c => c.PhoneNumber == identifier, ct)
            : await _db.Users.SingleOrDefaultAsync(u => u.Email == identifier.ToLower(), ct);

        if (user is null || _hasher.VerifyHashedPassword(user, user.PasswordHash, password ?? "") == PasswordVerificationResult.Failed)
            throw new BusinessRuleException("NFR4", "Wrong phone number / e-mail or password.", "Sai số điện thoại / e-mail hoặc mật khẩu.");
        if (!user.IsActive)
            throw new BusinessRuleException("FR31", "This account has been deactivated. Please contact SaigonBite.", "Tài khoản đã bị khoá. Vui lòng liên hệ SaigonBite.");
        if (user is Customer { IsVerified: false })
            throw new UnverifiedAccountException(user.Id);
        return ToSignedIn(user);
    }

    public Task<Customer?> FindCustomerAsync(int userId, CancellationToken ct = default) =>
        _db.Customers.SingleOrDefaultAsync(c => c.Id == userId, ct);

    public async Task<IReadOnlyList<User>> ListUsersAsync(UserRole? role, CancellationToken ct = default)
    {
        var q = _db.Users.Include(u => u.Hub).AsQueryable();
        if (role is not null) q = q.Where(u => u.Role == role);
        return await q.OrderBy(u => u.Role).ThenBy(u => u.FullName).ToListAsync(ct);
    }

    // Accounts are deactivated, never deleted, because orders refer to them (FR24).
    public async Task SetActiveAsync(int userId, bool active, Actor admin, CancellationToken ct = default)
    {
        var user = await _db.Users.SingleOrDefaultAsync(u => u.Id == userId, ct) ?? throw new NotFoundException("User not found.");
        if (user.Id == admin.UserId && !active)
            throw new BusinessRuleException("FR31", "You cannot deactivate your own account.", "Bạn không thể tự khoá tài khoản của mình.");
        user.IsActive = active;
        await _db.SaveChangesAsync(ct);
    }

    public async Task SetLanguageAsync(int userId, string language, CancellationToken ct = default)
    {
        var customer = await _db.Customers.SingleOrDefaultAsync(c => c.Id == userId, ct);
        if (customer is null) return;
        customer.PreferredLanguage = language == "en" ? "en" : "vi";
        await _db.SaveChangesAsync(ct);
    }

    private string IssueCode(Customer customer)
    {
        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("000000");
        customer.VerificationCodeHash = _hasher.HashPassword(customer, code);
        customer.VerificationExpiresUtc = _clock.UtcNow + CodeLifetime;
        customer.VerificationAttempts = 0;
        return code;
    }

    private static SignedInUser ToSignedIn(User u) => new(
        u.Id, u.FullName, u.Role, (u as Customer)?.CustomerType, u.HubId, (u as Customer)?.PreferredLanguage ?? "en");

    private static void RequireName(string fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName) || fullName.Trim().Length < 2)
            throw new BusinessRuleException("BR18", "Enter your full name.", "Vui lòng nhập họ tên.");
    }

    private static void RequirePassword(string password)
    {
        if (string.IsNullOrEmpty(password) || password.Length < MinPasswordLength)
            throw new BusinessRuleException("BR18", $"The password must have at least {MinPasswordLength} characters.", $"Mật khẩu phải có ít nhất {MinPasswordLength} ký tự.");
    }

    private static bool IsEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@')) return false;
        try { return new MailAddress(email).Address == email; }
        catch (FormatException) { return false; }
    }
}
