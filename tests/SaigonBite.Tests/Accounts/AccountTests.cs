using SaigonBite.Business.Accounts;
using SaigonBite.Business.Common;
using SaigonBite.Tests.Support;

namespace SaigonBite.Tests.Accounts;

// BR18 registration and A-03 simulated verification codes (FR1-FR4).
public class AccountTests
{
    private static readonly FixedClock Clock = new(new DateTime(2026, 11, 30, 15, 0, 0));

    [Theory(DisplayName = "AC-01 BR18 BVA/EP: Vietnamese mobile number = 10 digits starting 03, 05, 07, 08 or 09")]
    [InlineData("0912345678", true)]
    [InlineData("0312345678", true)]
    [InlineData("0212345678", false)]   // wrong prefix
    [InlineData("091234567", false)]    // 9 digits
    [InlineData("09123456789", false)]  // 11 digits
    [InlineData("09a2345678", false)]
    public void Phone(string phone, bool ok) => Assert.Equal(ok, AccountService.VietnamesePhone.IsMatch(phone));

    [Theory(DisplayName = "AC-02 BR18 BVA: passport number of 6 to 9 letters or digits")]
    [InlineData("AB1234", true)]
    [InlineData("AB12345", true)]
    [InlineData("GB4827193", true)]
    [InlineData("AB123", false)]
    [InlineData("AB12345678", false)]
    [InlineData("AB-1234", false)]
    public void Passport(string passport, bool ok) => Assert.Equal(ok, AccountService.Passport.IsMatch(passport));

    [Theory(DisplayName = "AC-03 BR18 BVA: password of at least 8 characters")]
    [InlineData("1234567", false)]
    [InlineData("12345678", true)]
    public async Task PasswordLength(string password, bool ok)
    {
        using var t = new TestDb(Clock, seed: false);
        var svc = new AccountService(t.Db, Clock);
        if (ok) Assert.True((await svc.RegisterLocalAsync("Nguyễn Văn A", "0901112223", password)).UserId > 0);
        else Assert.Equal("BR18", (await Assert.ThrowsAsync<BusinessRuleException>(() => svc.RegisterLocalAsync("Nguyễn Văn A", "0901112223", password))).RuleId);
    }

    [Fact(DisplayName = "AC-04 BR18 / FR2: the identifier is unique and the password is stored only as a salted hash")]
    public async Task UniqueAndHashed()
    {
        using var t = new TestDb(Clock, seed: false);
        var svc = new AccountService(t.Db, Clock);
        var r = await svc.RegisterTouristAsync("Emma Wilson", "gb4827193", "United Kingdom", "Emma@Example.com", "Secret#2026");
        var user = t.Db.ForeignTourists.Single(u => u.Id == r.UserId);
        Assert.Equal("GB4827193", user.PassportNumber);
        Assert.DoesNotContain("Secret#2026", user.PasswordHash);
        Assert.StartsWith("AQAAAA", user.PasswordHash);   // ASP.NET Core Identity v3 format (PBKDF2)
        await Assert.ThrowsAsync<BusinessRuleException>(() => svc.RegisterTouristAsync("Other", "GB4827193", "UK", "other@example.com", "Secret#2026"));
        await Assert.ThrowsAsync<BusinessRuleException>(() => svc.RegisterTouristAsync("Other", "FR1234567", "FR", "emma@example.com", "Secret#2026"));
    }

    [Fact(DisplayName = "AC-05 A-03: an unverified account cannot sign in; the right code verifies it")]
    public async Task VerifyThenSignIn()
    {
        using var t = new TestDb(Clock, seed: false);
        var svc = new AccountService(t.Db, Clock);
        var r = await svc.RegisterLocalAsync("Nguyễn Văn A", "0901112223", "Secret#2026");
        await Assert.ThrowsAsync<UnverifiedAccountException>(() => svc.SignInAsync("0901112223", "Secret#2026"));
        await svc.VerifyAsync(r.UserId, r.SimulatedCode);
        Assert.Equal("Nguyễn Văn A", (await svc.SignInAsync("0901112223", "Secret#2026")).Name);
    }

    [Fact(DisplayName = "AC-06 A-03 BVA: the code expires after 5 minutes")]
    public async Task CodeExpires()
    {
        using var t = new TestDb(Clock, seed: false);
        var clock = new FixedClock(Clock.VietnamNow);
        var svc = new AccountService(t.Db, clock);
        var r = await svc.RegisterLocalAsync("Nguyễn Văn A", "0901112223", "Secret#2026");
        clock.VietnamNow = clock.VietnamNow.AddMinutes(5).AddSeconds(1);
        Assert.Equal("A-03", (await Assert.ThrowsAsync<BusinessRuleException>(() => svc.VerifyAsync(r.UserId, r.SimulatedCode))).RuleId);
    }

    [Fact(DisplayName = "AC-07 A-03 BVA: after 5 wrong codes even the right code is refused")]
    public async Task FiveAttempts()
    {
        using var t = new TestDb(Clock, seed: false);
        var svc = new AccountService(t.Db, Clock);
        var r = await svc.RegisterLocalAsync("Nguyễn Văn A", "0901112223", "Secret#2026");
        var wrong = r.SimulatedCode == "000000" ? "111111" : "000000";
        for (var i = 0; i < 5; i++) await Assert.ThrowsAsync<BusinessRuleException>(() => svc.VerifyAsync(r.UserId, wrong));
        await Assert.ThrowsAsync<BusinessRuleException>(() => svc.VerifyAsync(r.UserId, r.SimulatedCode));
    }
}
