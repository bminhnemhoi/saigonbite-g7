using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using SaigonBite.Business.Accounts;
using SaigonBite.Business.Common;
using SaigonBite.Web.Infrastructure;

namespace SaigonBite.Web.Controllers;

[Route("account")]
public class AccountController : AppController
{
    private readonly IAccountService _accounts;
    public AccountController(IAccountService accounts) => _accounts = accounts;

    [HttpGet("login")]
    public IActionResult Login(string? returnUrl) => View(model: returnUrl);

    [HttpPost("login")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string identifier, string password, string? returnUrl)
    {
        try
        {
            var user = await _accounts.SignInAsync(identifier, password);
            await SignInAsync(user);
            var home = user.Role switch
            {
                Data.Entities.UserRole.Admin => "/admin",
                Data.Entities.UserRole.KitchenStaff => "/kitchen",
                Data.Entities.UserRole.Shipper => "/shipper",
                _ => "/hubs"
            };
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
                && (user.Role == Data.Entities.UserRole.Customer || IsWithinStaffArea(returnUrl, home)))
                return LocalRedirect(returnUrl);
            return Redirect(home);
        }
        catch (UnverifiedAccountException ex)
        {
            var code = await _accounts.ResendCodeAsync(ex.UserId);
            TempData["code"] = code.SimulatedCode;
            return Redirect($"/account/verify/{ex.UserId}");
        }
        catch (BusinessRuleException ex)
        {
            Fail(ex);
            ViewBag.Identifier = identifier;
            return View(model: returnUrl);
        }
    }

    private static bool IsWithinStaffArea(string returnUrl, string home) =>
        new PathString(returnUrl.Split('?', '#')[0]).StartsWithSegments(new PathString(home));

    [HttpGet("register")]
    public IActionResult Register(string? type) => View(model: type == "tourist" ? "tourist" : "local");

    [HttpPost("register/local")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RegisterLocal(string fullName, string phone, string password)
    {
        try
        {
            var r = await _accounts.RegisterLocalAsync(fullName, phone, password);
            TempData["code"] = r.SimulatedCode;
            return Redirect($"/account/verify/{r.UserId}");
        }
        catch (BusinessRuleException ex)
        {
            Fail(ex);
            Keep(("fullName", fullName), ("phone", phone));
            return View("Register", "local");
        }
    }

    [HttpPost("register/tourist")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RegisterTourist(string fullName, string passport, string nationality, string email, string password)
    {
        try
        {
            var r = await _accounts.RegisterTouristAsync(fullName, passport, nationality, email, password);
            TempData["code"] = r.SimulatedCode;
            return Redirect($"/account/verify/{r.UserId}");
        }
        catch (BusinessRuleException ex)
        {
            Fail(ex);
            Keep(("fullName", fullName), ("passport", passport), ("nationality", nationality), ("email", email));
            return View("Register", "tourist");
        }
    }

    [HttpGet("verify/{id:int}")]
    public async Task<IActionResult> Verify(int id)
    {
        var customer = await _accounts.FindCustomerAsync(id) ?? throw new NotFoundException("Account not found.");
        if (customer.IsVerified) return Redirect("/account/login");
        return View(customer);
    }

    [HttpPost("verify/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Verify(int id, string code)
    {
        try
        {
            var user = await _accounts.VerifyAsync(id, code);
            await SignInAsync(user);
            Ok("Tài khoản đã được xác minh. Chào mừng bạn đến SaigonBite!", "Your account is verified. Welcome to SaigonBite!");
            return Redirect("/hubs");
        }
        catch (BusinessRuleException ex)
        {
            Fail(ex);
            return Redirect($"/account/verify/{id}");
        }
    }

    [HttpPost("verify/{id:int}/resend")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Resend(int id)
    {
        var r = await _accounts.ResendCodeAsync(id);
        TempData["code"] = r.SimulatedCode;
        return Redirect($"/account/verify/{id}");
    }

    [HttpPost("logout")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        HttpContext.Session.Clear();
        Response.Cookies.Delete(GradingDemo.GrantCookie);
        return Redirect("/");
    }

    [HttpGet("denied")]
    public IActionResult Denied()
    {
        Response.StatusCode = 403;
        return View("~/Views/Error/Status.cshtml");
    }

    // Refills the form after a rule rejected it (passwords are never echoed back).
    private void Keep(params (string Name, string Value)[] fields)
    {
        foreach (var (name, value) in fields) ViewData["f_" + name] = value;
    }

    private async Task SignInAsync(SignedInUser user)
    {
        await HttpContext.SignInAsync(CurrentUser.ToPrincipal(user));
        Response.Cookies.Append(Lang.Cookie, user.Language, new CookieOptions { IsEssential = true, Expires = DateTimeOffset.UtcNow.AddYears(1) });
    }
}
