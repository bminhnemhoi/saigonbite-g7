using System.Security.Claims;
using SaigonBite.Business.Accounts;
using SaigonBite.Business.Common;
using SaigonBite.Data.Entities;

namespace SaigonBite.Web.Infrastructure;

public static class AppClaims
{
    public const string CustomerType = "sb:ctype";
    public const string Hub = "sb:hub";
    public const string Language = "sb:lang";
}

public static class CurrentUser
{
    public static ClaimsPrincipal ToPrincipal(SignedInUser u)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, u.Id.ToString()),
            new(ClaimTypes.Name, u.Name),
            new(ClaimTypes.Role, u.Role.ToString()),
            new(AppClaims.Language, u.Language)
        };
        if (u.CustomerType is not null) claims.Add(new Claim(AppClaims.CustomerType, u.CustomerType.ToString()!));
        if (u.HubId is not null) claims.Add(new Claim(AppClaims.Hub, u.HubId.ToString()!));
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "Cookies"));
    }

    public static int UserId(this ClaimsPrincipal p) => int.Parse(p.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public static CustomerType? CustomerType(this ClaimsPrincipal p) =>
        Enum.TryParse<CustomerType>(p.FindFirstValue(AppClaims.CustomerType), out var t) ? t : null;

    public static Actor ToActor(this ClaimsPrincipal p) => new(
        p.UserId(),
        Enum.Parse<UserRole>(p.FindFirstValue(ClaimTypes.Role)!),
        p.Identity?.Name ?? "",
        int.TryParse(p.FindFirstValue(AppClaims.Hub), out var hub) ? hub : null,
        p.CustomerType());

    public static string Initials(this ClaimsPrincipal p)
    {
        var parts = (p.Identity?.Name ?? "?").Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length == 1 ? parts[0][..1] : $"{parts[^2][0]}{parts[^1][0]}".ToUpperInvariant();
    }
}
