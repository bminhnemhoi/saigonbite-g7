using SaigonBite.Business.Orders;
using SaigonBite.Business.Payments;
using SaigonBite.Business.Payments.PayPal;
using SaigonBite.Business.Payments.VnPay;
using SaigonBite.Business.Pricing;
using SaigonBite.Business.Reports;

namespace SaigonBite.Web.Infrastructure;

public static class OrderingRegistration
{
    // UC1 Place and Manage Orders (owner 524H0055) and Tier 4 (a) PayPal sandbox.
    public static IServiceCollection AddSaigonBiteOrdering(this IServiceCollection services, IConfiguration config)
    {
        services.AddSingleton<IPricingService, PricingService>();
        services.AddSingleton<IOrderStateMachine, OrderStateMachine>();
        services.AddScoped<IOrderService, OrderService>();
        services.AddScoped<IRevenueReportService, RevenueReportService>();

        // Strategy pattern: one registration per payment method. The resolver receives all of them.
        services.AddScoped<IPaymentStrategy, MoMoStrategy>();
        services.AddScoped<IPaymentStrategy, VnPayCheckoutStrategy>();
        services.AddScoped<IPaymentStrategy, CashOnDeliveryStrategy>();
        services.AddScoped<IPaymentStrategy, ApplePayStrategy>();
        services.AddScoped<IPaymentStrategy, PayPalSandboxStrategy>();
        services.AddScoped<IPaymentStrategy, ZaloPayStrategy>();          // Week 5 Change Request
        services.AddScoped<IPaymentStrategyResolver, PaymentStrategyResolver>();

        // PayPal sandbox: client id and secret come from user secrets or environment variables, never from Git.
        services.Configure<PayPalOptions>(config.GetSection(PayPalOptions.Section));
        services.AddHttpClient<IPayPalClient, PayPalClient>(c => c.Timeout = TimeSpan.FromSeconds(20));
        services.AddOptions<VnPayOptions>().Bind(config.GetSection(VnPayOptions.Section))
            .Validate(o => VnPayOptions.IsDisabled(o) || o.IsConfigured, "VNPay Sandbox requires TmnCode, HashSecret, HTTPS ReturnUrl and RefundIpAddress.")
            .ValidateOnStart();
        services.AddHttpClient<VnPaySandbox>(c => c.Timeout = TimeSpan.FromSeconds(20));
        return services;
    }
}
