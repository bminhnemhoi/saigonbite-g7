using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using SaigonBite.Business.Common;
using SaigonBite.Data;
using SaigonBite.Web.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<SaigonBiteDbContext>(o =>
    o.UseSqlServer(builder.Configuration.GetConnectionString("SaigonBite")));
// Real Vietnam time, unless the end-to-end tests start the clock at a fixed moment (Clock:StartVietnamTime).
var start = builder.Configuration["Clock:StartVietnamTime"];
builder.Services.AddSingleton<IClock>(string.IsNullOrEmpty(start)
    ? new VietnamClock()
    : new ShiftedClock(DateTime.Parse(start, System.Globalization.CultureInfo.InvariantCulture)));

builder.Services.AddSaigonBiteCore();                            // accounts, hubs + load (UC2), catalogue, settings, R2, dashboard
builder.Services.AddSaigonBiteOrdering(builder.Configuration);   // UC1: pricing, state machine, payment strategies, orders, R1, PayPal
builder.Services.AddSaigonBiteWeb();                             // language, cart, delivery area

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/account/login";
        o.AccessDeniedPath = "/account/denied";
        o.ExpireTimeSpan = TimeSpan.FromHours(8);
        o.SlidingExpiration = true;
        o.Cookie.Name = "sb_auth";
        o.Cookie.HttpOnly = true;
        o.Cookie.SameSite = SameSiteMode.Lax;
    });
builder.Services.AddAuthorization();
builder.Services.AddSession(o =>
{
    o.Cookie.Name = "sb_session";
    o.IdleTimeout = TimeSpan.FromHours(4);
    o.Cookie.HttpOnly = true;
    o.Cookie.IsEssential = true;
});
builder.Services.AddControllersWithViews(o => o.Filters.Add<ErrorFilter>());

var app = builder.Build();

await app.Services.PrepareDatabaseAsync(app.Configuration);

if (!app.Environment.IsDevelopment())
    app.UseExceptionHandler("/error/500");
app.UseStatusCodePagesWithReExecute("/error/{0}");
app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

// Lets integration tests start the app.
public partial class Program { }
