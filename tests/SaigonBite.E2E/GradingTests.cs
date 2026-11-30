using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace SaigonBite.E2E;

[Collection("e2e")]
public sealed class GradingTests(E2EFixture fixture)
{
    [GradingFact(DisplayName = "E2E-09 Grading roles follow one order from checkout to delivery")]
    public async Task SwitchRolesAsync()
    {
        var code = Environment.GetEnvironmentVariable("Grading__Code")!;

        // Keep the grading code out of the Playwright trace. The browser context
        // still gets the normal HTTP cookies and CSRF checks from the app.
        await using var context = await fixture.Browser.NewContextAsync(new()
        {
            BaseURL = E2EFixture.BaseUrl, ViewportSize = new() { Width = 360, Height = 800 }
        });
        var page = await context.NewPageAsync();
        await page.GotoAsync("/demo");
        await Expect(page.GetByTestId("grade-admin")).ToHaveCountAsync(0);
        var denied = await page.GotoAsync("/admin");
        Assert.Contains("/account/login", denied!.Url);
        await page.GotoAsync("/demo");
        await page.Locator("#grading-code").FillAsync("invalid-code");
        await page.Locator(".grading-unlock button").ClickAsync();
        await Expect(page.GetByTestId("error")).ToBeVisibleAsync();
        await UnlockAsync(page, code);
        await Expect(page.GetByTestId("grade-admin")).ToBeVisibleAsync();

        await page.GetByTestId("grade-local").ClickAsync();
        await Flows.AddItemsAsync(page, "TD", ("Phở bò tái", 2), ("Bánh mì thịt nướng", 1));
        await Expect(page.Locator("input[value=CashOnDelivery]")).ToBeCheckedAsync();
        var orderUrl = await Flows.PlaceAsync(page, "CashOnDelivery");
        var orderCode = (await page.Locator("h1 .mono").InnerTextAsync()).Trim();
        await SwitchAsync(page, "kitchen");
        await Expect(page.GetByTestId($"confirm-{orderCode}")).ToBeVisibleAsync();
        await Flows.KitchenMoveAsync(page, orderCode, "confirm", "prepare", "ready");
        await SwitchAsync(page, "admin");
        var rider = page.Locator($"tr[data-order={orderCode}] select");
        await Expect(rider.Locator("option:checked")).ToHaveTextAsync("Shipper demo");
        await page.GetByTestId($"assign-{orderCode}").ClickAsync();
        await SwitchAsync(page, "shipper");
        await page.GetByTestId($"pickup-{orderCode}").ClickAsync();
        await Expect(page.GetByTestId($"deliver-{orderCode}")).ToBeDisabledAsync();
        await page.GetByTestId($"cash-{orderCode}").ClickAsync();
        await page.GetByTestId($"deliver-{orderCode}").ClickAsync();
        await SwitchAsync(page, "local");
        await Expect(page).ToHaveURLAsync(orderUrl);
        await Expect(page.GetByTestId("status")).ToHaveTextAsync("Đã giao");

        await SwitchAsync(page, "tourist");
        await Flows.AddItemsAsync(page, "TD", ("Phở bò tái", 2));
        await Expect(page.Locator("input[value=CashOnDelivery]")).ToBeCheckedAsync();
        await Flows.PlaceAsync(page, "CashOnDelivery");
        await Expect(page.GetByTestId("status")).ToHaveTextAsync("Đã đặt");
        Assert.Equal(403, (await page.GotoAsync(orderUrl))!.Status);
    }

    [GradingFact(DisplayName = "E2E-10 Grading VNPay simulation refunds an eligible cancellation")]
    public async Task RefundSimulatedVnPayAsync()
    {
        await using var session = await Session.StartAsync(fixture, "E2E-10");
        var page = session.Page;
        await page.GotoAsync("/demo");
        await page.GetByTestId("grade-local").ClickAsync();
        await Flows.AddItemsAsync(page, "TD", ("Phở bò tái", 2));
        var method = await page.Locator("[data-method=VnPaySimulation]").CountAsync() == 1 ? "VnPaySimulation" : "VnPay";
        await Flows.PlaceAsync(page, method);
        await Expect(page.GetByTestId("payment-status")).ToHaveTextAsync("Đã thanh toán");
        page.Dialog += async (_, dialog) => await dialog.AcceptAsync();
        await page.GetByTestId("cancel-order").ClickAsync();
        await Expect(page.GetByTestId("payment-status")).ToHaveTextAsync("Đã hoàn tiền");
        await session.ShotAsync("simulated-refund");
    }

    [GradingFact(DisplayName = "E2E-11 Role navigation and ordering controls are usable in VI and EN")]
    public async Task ResponsiveAndBilingualAsync()
    {
        await using var context = await fixture.Browser.NewContextAsync(new() { BaseURL = E2EFixture.BaseUrl });
        var page = await context.NewPageAsync();
        await page.GotoAsync("/demo");
        await UnlockAsync(page, Environment.GetEnvironmentVariable("Grading__Code")!);

        await page.GetByTestId("grade-local").ClickAsync();
        await Flows.AddItemsAsync(page, "TD", ("Phở bò tái", 2));
        await CheckScreenAsync(page, page.GetByTestId("place-order"));
        await Flows.PlaceAsync(page, "CashOnDelivery");
        await CheckScreenAsync(page, page.GetByTestId("grading-switch"));

        foreach (var role in new[] { "kitchen", "admin", "shipper", "tourist" })
        {
            await SwitchAsync(page, role);
            await CheckScreenAsync(page, page.GetByTestId("grading-switch"));
        }

        await SwitchAsync(page, "admin");
        await context.ClearCookiesAsync(new BrowserContextClearCookiesOptions { Name = "sb_grading" });
        Assert.Contains("/account/login", (await page.GotoAsync("/admin"))!.Url);
    }

    private static async Task UnlockAsync(IPage page, string code)
    {
        await page.Locator("#grading-code").FillAsync(code);
        await page.Locator(".grading-unlock button").ClickAsync();
    }

    private static async Task CheckScreenAsync(IPage page, ILocator control)
    {
        foreach (var width in new[] { 360, 768, 1280 })
        {
            await page.SetViewportSizeAsync(width, 900);
            foreach (var language in new[] { "en", "vi" })
            {
                await page.Locator($".sb-lang a[href^='/lang/{language}']").ClickAsync();
                await Expect(page.Locator("html")).ToHaveAttributeAsync("lang", language);
                var box = await control.BoundingBoxAsync();
                Assert.NotNull(box);
                Assert.True(box.X >= -1 && box.X + box.Width <= width + 1,
                    $"Control clips at {page.Url} ({language}, {width}px).");
            }
        }
    }

    private static async Task SwitchAsync(IPage page, string role)
    {
        await page.GetByTestId("grading-switch").ClickAsync();
        await page.GetByTestId($"grade-{role}").ClickAsync();
    }
}

public sealed class GradingFactAttribute : FactAttribute
{
    public GradingFactAttribute()
    {
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("Grading__Code")))
            Skip = "Run with the grading demo enabled on an isolated demo database.";
    }
}
