using System.Globalization;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace SaigonBite.E2E;

public sealed class OrderFlowTests
{
    [E2EFact, Trait("Category", "E2E")]
    public async Task LocalOrderFromQuoteToCashDeliveryAndRevenue()
    {
        using IPlaywright playwright = await Playwright.CreateAsync();
        await using IBrowser browser = await LaunchAsync(playwright);
        await using IBrowserContext context = await browser.NewContextAsync(new()
        {
            ViewportSize = new ViewportSize { Width = 390, Height = 844 }
        });
        IPage page = await context.NewPageAsync();
        await LoginAsync(page, "admin");
        await page.GotoAsync(Root + "/orders/revenue");
        decimal priorRevenue = ReadDong(await page.GetByTestId("revenue-total").InnerTextAsync());

        await LoginAsync(page, "local");
        await TraceAsync(page.Context, "local-checkout", async () =>
        {
            await page.GetByRole(AriaRole.Link, new() { Name = "Đặt món" }).ClickAsync();
            await page.GetByLabel("Bếp giao hàng").SelectOptionAsync("1");
            await ClickAsync(page, "Xem thực đơn");
            await page.GetByLabel("Số lượng Phở bò tái", new() { Exact = true }).FillAsync("2");
            await page.GetByLabel("Địa chỉ giao hàng", new() { Exact = false }).FillAsync("01 Lê Lợi, Quận 1");
            await ClickAsync(page, "Xem giá");
            await Expect(page.Locator("output")).ToBeVisibleAsync();
            await ClickAsync(page, "Đặt đơn");
            await Expect(page.GetByTestId("order-status")).ToHaveTextAsync("Đã đặt");
            await page.GetByRole(AriaRole.Link, new() { Name = "Sửa đơn" }).ClickAsync();
            await page.GetByLabel("Số lượng Phở bò tái", new() { Exact = true }).FillAsync("3");
            await ClickAsync(page, "Lưu thay đổi");
            await Expect(page.GetByText("3 × Phở bò tái")).ToBeVisibleAsync();
        });

        string orderUrl = page.Url;
        await LoginAsync(page, "tourist");
        IAPIResponse forbidden = await context.APIRequest.GetAsync(orderUrl);
        Assert.Equal(403, forbidden.Status);

        await LoginAsync(page, "kitchen");
        await TraceAsync(page.Context, "kitchen-transitions", async () =>
        {
            await page.GotoAsync(orderUrl);
            await ClickAsync(page, "Đã xác nhận");
            await ClickAsync(page, "Đang chuẩn bị");
            await ClickAsync(page, "Sẵn sàng");
        });

        await LoginAsync(page, "admin");
        await page.GotoAsync(orderUrl);
        await ClickAsync(page, "Phân công giao hàng");

        await LoginAsync(page, "shipper");
        await TraceAsync(page.Context, "cod-delivery", async () =>
        {
            await page.GotoAsync(orderUrl);
            await ClickAsync(page, "Đang giao");
            await ClickAsync(page, "Đã giao");
            await Expect(page.GetByRole(AriaRole.Alert)).ToBeVisibleAsync();
            await page.GotoAsync(orderUrl);
            await page.GetByLabel("Đã thu", new() { Exact = false }).CheckAsync();
            await ClickAsync(page, "Đã giao");
            await Expect(page.GetByTestId("order-status")).ToHaveTextAsync("Đã giao");
            await Expect(page.GetByTestId("payment-status")).ToHaveTextAsync("Đã thanh toán");
        });
        decimal total = ReadDong(await page.Locator("output").InnerTextAsync());

        await LoginAsync(page, "admin");
        await TraceAsync(page.Context, "revenue-r1", async () =>
        {
            await page.GetByRole(AriaRole.Link, new() { Name = "Báo cáo doanh thu R1" }).ClickAsync();
            await Expect(page.GetByText("Bếp Việt", new() { Exact = true })).ToBeVisibleAsync();
            await Expect(page.GetByText("Tiền mặt (COD)", new() { Exact = true })).ToBeVisibleAsync();
            decimal revenue = ReadDong(await page.GetByTestId("revenue-total").InnerTextAsync());
            Assert.Equal(priorRevenue + total, revenue);
        });
    }

    [E2EFact, Trait("Category", "E2E")]
    public async Task CancellingPaidOrderRefundsItAndRemovesItFromRevenue()
    {
        using IPlaywright playwright = await Playwright.CreateAsync();
        await using IBrowser browser = await LaunchAsync(playwright);
        IPage page = await browser.NewPageAsync();
        await LoginAsync(page, "admin");
        await page.GotoAsync(Root + "/orders/revenue");
        string priorRevenue = await page.GetByTestId("revenue-total").InnerTextAsync();

        await LoginAsync(page, "tourist");
        await TraceAsync(page.Context, "tourist-cancellation", async () =>
        {
            await page.GotoAsync(Root + "/orders/checkout?hubId=1");
            await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Checkout", Exact = true })).ToBeVisibleAsync();
            await page.GetByLabel("Quantity Phở bò tái").FillAsync("2");
            await page.GetByLabel("Delivery address", new() { Exact = false }).FillAsync("Hotel Saigon, room 305");
            await page.GetByText("Apple Pay", new() { Exact = true }).ClickAsync();
            await ClickAsync(page, "Place order");
            await Expect(page.GetByTestId("payment-status")).ToHaveTextAsync("Paid");
            await ClickAsync(page, "Cancel order");
            await Expect(page.GetByTestId("order-status")).ToHaveTextAsync("Cancelled");
            await Expect(page.GetByTestId("payment-status")).ToHaveTextAsync("Refunded");
        });

        await LoginAsync(page, "admin");
        await page.GotoAsync(Root + "/orders/revenue");
        await Expect(page.GetByTestId("revenue-total")).ToHaveTextAsync(priorRevenue);
        await Expect(page.GetByText("Apple Pay", new() { Exact = true })).ToHaveCountAsync(0);
    }

    [E2EFact(paypal: true), Trait("Category", "E2E")]
    public async Task TouristCanApproveCaptureAndRefundPayPalSandboxPayment()
    {
        using IPlaywright playwright = await Playwright.CreateAsync();
        await using IBrowser browser = await LaunchAsync(playwright);
        IPage page = await browser.NewPageAsync();
        await LoginAsync(page, "tourist");
        await page.GotoAsync(Root + "/orders/checkout?hubId=1");
        await page.GetByLabel("Quantity Phở bò tái").FillAsync("2");
        await page.GetByLabel("Delivery address", new() { Exact = false }).FillAsync("Hotel Saigon, room 305");
        await page.GetByText("PayPal", new() { Exact = true }).ClickAsync();
        await ClickAsync(page, "Place order");
        await page.WaitForURLAsync("https://www.sandbox.paypal.com/**");
        await page.Locator("#email").FillAsync(Environment.GetEnvironmentVariable("SAIGONBITE_PAYPAL_BUYER")!);
        if (!await page.Locator("#password").IsVisibleAsync())
            await page.Locator("#btnNext").ClickAsync();
        await page.Locator("#password").FillAsync(Environment.GetEnvironmentVariable("SAIGONBITE_PAYPAL_BUYER_PASSWORD")!);
        await page.Locator("#btnLogin").ClickAsync();
        await page.GetByRole(AriaRole.Button, new() { NameRegex = new("Pay Now|Complete Purchase|Continue", System.Text.RegularExpressions.RegexOptions.IgnoreCase) }).ClickAsync();
        await Expect(page.GetByTestId("payment-status")).ToHaveTextAsync("Paid", new() { Timeout = 60_000 });
        await TraceAsync(page.Context, "paypal-refund", async () =>
        {
            await ClickAsync(page, "Cancel order");
            await Expect(page.GetByTestId("payment-status")).ToHaveTextAsync("Refunded");
        });
    }

    private static async Task TraceAsync(IBrowserContext context, string name, Func<Task> action)
    {
        string? directory = Environment.GetEnvironmentVariable("SAIGONBITE_E2E_ARTIFACTS");
        if (string.IsNullOrWhiteSpace(directory))
        {
            await action();
            return;
        }

        Directory.CreateDirectory(directory);
        await context.Tracing.StartAsync(new() { Screenshots = true, Snapshots = true });
        try
        {
            await action();
        }
        finally
        {
            await context.Tracing.StopAsync(new() { Path = Path.Combine(directory, $"{name}.zip") });
        }
    }

    private static string Root => Environment.GetEnvironmentVariable("SAIGONBITE_E2E_URL")!.TrimEnd('/');

    private static decimal ReadDong(string amount)
        => decimal.Parse(amount.TrimEnd('₫').Trim(), CultureInfo.GetCultureInfo("vi-VN"));

    private static Task<IBrowser> LaunchAsync(IPlaywright playwright) => playwright.Chromium.LaunchAsync(new()
    {
        Channel = Environment.GetEnvironmentVariable("SAIGONBITE_E2E_BROWSER")
    });

    private static async Task LoginAsync(IPage page, string username)
    {
        await page.Context.ClearCookiesAsync();
        await page.GotoAsync(Root + "/account/signin");
        await page.GetByLabel("Tên đăng nhập").FillAsync(username);
        await page.GetByLabel("Mật khẩu").FillAsync(Environment.GetEnvironmentVariable("Demo__Password")!);
        await ClickAsync(page, "Đăng nhập");
        await page.WaitForURLAsync("**/orders");
    }

    private static Task ClickAsync(IPage page, string name) => page.GetByRole(AriaRole.Button, new() { Name = name, Exact = true }).ClickAsync();
}

public sealed class E2EFactAttribute : FactAttribute
{
    public E2EFactAttribute(bool paypal = false)
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("SAIGONBITE_E2E_URL"))
            || string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("Demo__Password")))
            Skip = "Set SAIGONBITE_E2E_URL and Demo__Password for a running demo instance.";
        else if (paypal && (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("SAIGONBITE_PAYPAL_BUYER"))
            || string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("SAIGONBITE_PAYPAL_BUYER_PASSWORD"))))
            Skip = "Provide a PayPal sandbox buyer account for the live test.";
    }
}
