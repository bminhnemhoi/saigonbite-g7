using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using SaigonBite.Business.Common;
using SaigonBite.Data;
using SaigonBite.Web.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Shared IIS hosting can keep grading settings in a separate private file.
var gradingFile = new ConfigurationBuilder()
    .SetBasePath(builder.Environment.ContentRootPath)
    .AddJsonFile("grading.settings.json", optional: true)
    .Build();
foreach (var key in new[] { "Grading:Enabled", "Grading:PublicRoles", "Grading:EndsUtc" })
{
    if (builder.Configuration[key] is null && gradingFile[key] is { } value)
        builder.Configuration[key] = value;
}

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
        o.Events.OnValidatePrincipal = context =>
        {
            var role = context.Principal?.FindFirst(GradingDemo.Claim)?.Value;
            if (role is not null)
            {
                var demo = context.HttpContext.RequestServices.GetRequiredService<GradingDemo>();
                if (!demo.Enabled)
                    context.RejectPrincipal();
            }
            return Task.CompletedTask;
        };
        o.Cookie.Name = "sb_auth";
        o.Cookie.HttpOnly = true;
        o.Cookie.SameSite = SameSiteMode.Lax;
    });
builder.Services.AddAuthorization(options => options.AddPolicy(GradingDemo.FullAdminPolicy,
    policy => policy.RequireRole("Admin").RequireAssertion(context => !context.User.HasClaim(claim => claim.Type == GradingDemo.Claim))));
builder.Services.AddSession(o =>
{
    o.Cookie.Name = "sb_session";
    o.IdleTimeout = TimeSpan.FromHours(4);
    o.Cookie.HttpOnly = true;
    o.Cookie.IsEssential = true;
});
builder.Services.AddControllersWithViews(o => o.Filters.Add<ErrorFilter>());

builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.MimeTypes = new[] { "text/css", "text/javascript", "application/javascript", "image/svg+xml" };
});

var app = builder.Build();

await app.Services.PrepareDatabaseAsync(app.Configuration);

if (!app.Environment.IsDevelopment())
    app.UseExceptionHandler("/error/500");
app.UseStatusCodePagesWithReExecute("/error/{0}");
// Compress public assets only. Dynamic HTML can contain antiforgery tokens.
app.UseWhen(context => context.Request.Path.StartsWithSegments("/css")
    || context.Request.Path.StartsWithSegments("/lib")
    || context.Request.Path.StartsWithSegments("/img"),
    assets => assets.UseResponseCompression());
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = context => context.Context.Response.Headers.CacheControl = "public, max-age=3600"
});
app.UseRouting();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

// Lets integration tests start the app.
public partial class Program { }
