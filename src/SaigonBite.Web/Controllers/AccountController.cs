using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SaigonBite.Data;

namespace SaigonBite.Web.Controllers;

[Route("account")]
public sealed class AccountController(UserManager<AppUser> users, SignInManager<AppUser> signIn) : Controller
{
    [HttpGet("signin")]
    public IActionResult Login(string? returnUrl) => View(model: returnUrl);

    [HttpPost("signin")]
    public async Task<IActionResult> Login(string username, string password, string? returnUrl)
    {
        AppUser? user = string.IsNullOrWhiteSpace(username) ? null : await users.FindByNameAsync(username);
        if (user is { Active: true } && !string.IsNullOrEmpty(password))
        {
            var result = await signIn.PasswordSignInAsync(user, password, false, lockoutOnFailure: true);
            if (result.Succeeded)
                return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl! : "/orders");
        }
        ModelState.AddModelError("", "Tên đăng nhập hoặc mật khẩu chưa đúng.");
        return View(model: returnUrl);
    }

    [Authorize, HttpPost("signout")]
    public async Task<IActionResult> Logout()
    {
        await signIn.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }
}
