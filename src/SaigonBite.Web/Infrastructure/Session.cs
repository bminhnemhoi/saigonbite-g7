using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using SaigonBite.Business.Catalog;
using SaigonBite.Business.Common;

namespace SaigonBite.Web.Infrastructure;

public sealed class CartItem
{
    public int MenuItemId { get; set; }
    public int Quantity { get; set; }
}

// The cart lives in the session until checkout. It holds items of one hub only (BR12).
public sealed class Cart
{
    public int? HubId { get; set; }
    public List<CartItem> Items { get; set; } = new();
    public string? VoucherCode { get; set; }
    public string? AddressNote { get; set; }
    public int Count => Items.Sum(i => i.Quantity);
}

public sealed class CartStore
{
    private const string Key = "sb_cart";
    private readonly IHttpContextAccessor _http;
    public CartStore(IHttpContextAccessor http) => _http = http;

    public Cart Get()
    {
        var json = _http.HttpContext?.Session.GetString(Key);
        return json is null ? new Cart() : JsonSerializer.Deserialize<Cart>(json) ?? new Cart();
    }

    public void Save(Cart cart) => _http.HttpContext?.Session.SetString(Key, JsonSerializer.Serialize(cart));
    public void Clear() => _http.HttpContext?.Session.Remove(Key);
}

// The delivery area the customer picked in the top bar ("Giao đến"). Distances are stored per area (FR34).
public sealed class AreaSelection
{
    public const string Cookie = "sb_area";
    private readonly IHttpContextAccessor _http;
    private readonly ICatalogService _catalog;

    public AreaSelection(IHttpContextAccessor http, ICatalogService catalog)
    {
        _http = http;
        _catalog = catalog;
    }

    public async Task<int> CurrentIdAsync()
    {
        var areas = await _catalog.AreasAsync();
        if (int.TryParse(_http.HttpContext?.Request.Cookies[Cookie], out var id) && areas.Any(a => a.Id == id)) return id;
        return areas.First().Id;
    }

    public void Set(int areaId) =>
        _http.HttpContext?.Response.Cookies.Append(Cookie, areaId.ToString(),
            new CookieOptions { HttpOnly = true, IsEssential = true, Expires = DateTimeOffset.UtcNow.AddDays(30) });
}

// Maps business exceptions that escape a controller to the right page.
public sealed class ErrorFilter : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        context.Result = context.Exception switch
        {
            ForbiddenException => new ViewResult { ViewName = "~/Views/Error/Status.cshtml", StatusCode = 403 },
            NotFoundException => new ViewResult { ViewName = "~/Views/Error/Status.cshtml", StatusCode = 404 },
            _ => context.Result
        };
        if (context.Result is not null) context.ExceptionHandled = true;
    }
}

public static class WebRegistration
{
    public static IServiceCollection AddSaigonBiteWeb(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<Lang>();
        services.AddScoped<CartStore>();
        services.AddScoped<AreaSelection>();
        services.AddSingleton<DemoCustomerAccounts>();
        services.AddSingleton<GradingDemo>();
        return services;
    }
}
