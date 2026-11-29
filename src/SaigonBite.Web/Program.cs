using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.FileProviders;
using Microsoft.EntityFrameworkCore;
using SaigonBite.Business;
using SaigonBite.Data;
using SaigonBite.Web;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    options.Filters.Add<OrderErrorFilter>();
});
string? connection = builder.Configuration.GetConnectionString("SaigonBite");
bool seed = builder.Environment.IsDevelopment() && builder.Configuration.GetValue<bool>("Demo:Seed");
if (string.IsNullOrWhiteSpace(connection) && !seed)
    throw new InvalidOperationException("Configure ConnectionStrings:SaigonBite or enable development demo mode.");

builder.Services.AddDbContext<SaigonBiteDbContext>(options =>
{
    if (string.IsNullOrWhiteSpace(connection))
        options.UseSqlite(builder.Configuration.GetConnectionString("Demo") ?? "Data Source=saigonbite-demo.db");
    else
        options.UseSqlServer(connection);
});
builder.Services.AddIdentity<AppUser, IdentityRole>().AddEntityFrameworkStores<SaigonBiteDbContext>();
builder.Services.ConfigureApplicationCookie(options => options.LoginPath = "/account/signin");
builder.Services.AddScoped<OrderService>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddHttpClient<PayPalSandboxStrategy>();
builder.Services.AddSingleton(new PayPalOptions(builder.Configuration["PayPal:ClientId"],
    builder.Configuration["PayPal:Secret"], builder.Configuration.GetValue<decimal>("PayPal:VndPerUsd")));
builder.Services.AddScoped<IPaymentStrategy, CodPayment>();
builder.Services.AddScoped<IPaymentStrategy, MoMoPayment>();
builder.Services.AddScoped<IPaymentStrategy, VnPayPayment>();
builder.Services.AddScoped<IPaymentStrategy, ApplePayPayment>();
builder.Services.AddScoped<IPaymentStrategy>(services => services.GetRequiredService<PayPalSandboxStrategy>());

var app = builder.Build();
if (seed || builder.Configuration.GetValue<bool>("Database:Initialize"))
{
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<SaigonBiteDbContext>();
    await db.Database.EnsureCreatedAsync();
    if (seed)
        await DemoData.SeedAsync(db, scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>(),
            builder.Configuration["Demo:Password"] ?? throw new InvalidOperationException("Set Demo:Password to seed demo accounts."));
}

if (!app.Environment.IsDevelopment())
    app.UseHsts();
app.UseStaticFiles();
string assets = Path.Combine(AppContext.BaseDirectory, "wwwroot", "assets");
if (Directory.Exists(assets))
{
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new PhysicalFileProvider(assets),
        RequestPath = "/assets"
    });
}
app.UseAuthentication();
app.UseAuthorization();
app.MapGet("/", () => Results.Redirect("/orders"));
app.MapControllers();
app.Run();
