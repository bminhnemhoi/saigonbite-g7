using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace SaigonBite.E2E;

[Collection("e2e")]
public sealed class GradingTests(E2EFixture fixture)
{
    [GradingFact(DisplayName = "E2E-09 Grading roles follow one order from checkout to delivery")]
    public async Task SwitchRolesAsync()
    {
        await using var context = await fixture.Browser.NewContextAsync(new()
        {
            BaseURL = E2EFixture.BaseUrl, ViewportSize = new() { Width = 360, Height = 800 }
        });
        var page = await context.NewPageAsync();
        await page.GotoAsync("/demo");
        await Expect(page.GetByTestId("grade-admin")).ToBeVisibleAsync();
        await Expect(page.Locator("#grading-code")).ToHaveCountAsync(0);
        var denied = await page.GotoAsync("/admin");
        Assert.Contains("/account/login", denied!.Url);
        await page.GotoAsync("/demo");

        await page.GetByTestId("grade-local").ClickAsync();
        await Flows.AddItemsAsync(page, "TD", ("Phở bò tái", 2), ("Bánh mì thịt nướng", 1));
        await Expect(page.Locator("input[value=CashOnDelivery]")).ToBeCheckedAsync();
        var orderUrl = await Flows.PlaceAsync(page, "CashOnDelivery");
        var orderCode = (await page.Locator("h1 .mono").InnerTextAsync()).Trim();
        await page.GetByTestId("grade-next-role").ClickAsync();
        await Expect(page.GetByTestId($"confirm-{orderCode}")).ToBeVisibleAsync();
        await Flows.KitchenMoveAsync(page, orderCode, "confirm", "prepare", "ready");
        await page.GetByTestId("grade-next-assignment").ClickAsync();
        var rider = page.Locator($"tr[data-order={orderCode}] select");
        await Expect(rider.Locator("option:checked")).ToHaveTextAsync("Shipper demo");
        await page.GetByTestId($"assign-{orderCode}").ClickAsync();
        await page.GetByTestId("grade-next-shipper").ClickAsync();
        await page.GetByTestId($"pickup-{orderCode}").ClickAsync();
        await Expect(page.GetByTestId($"deliver-{orderCode}")).ToBeDisabledAsync();
        await page.GetByTestId($"cash-{orderCode}").ClickAsync();
        await page.GetByTestId($"deliver-{orderCode}").ClickAsync();
        await page.GetByTestId("grade-next-customer").ClickAsync();
        await Expect(page).ToHaveURLAsync(orderUrl);
        await Expect(page.GetByTestId("status")).ToHaveTextAsync("Đã giao");

        await page.GotoAsync("/demo");
        await page.GetByTestId("grade-hubs").ClickAsync();
        await Expect(page.GetByTestId("hub-table")).ToBeVisibleAsync();
        await page.GotoAsync("/demo");
        await page.GetByTestId("grade-revenue").ClickAsync();
        await Expect(page.GetByTestId("r1-category")).ToBeVisibleAsync();
        await page.GotoAsync("/demo");
        await page.GetByTestId("grade-utilization").ClickAsync();
        await Expect(page).ToHaveURLAsync(new Regex("/admin/reports/utilization$"));
        await Expect(page.GetByRole(AriaRole.Heading, new() { Level = 1 })).ToHaveTextAsync("Báo cáo hiệu suất bếp");

        await page.GetByTestId("grading-switch").ClickAsync();
        await page.GetByRole(AriaRole.Link, new() { Name = "Trang dùng thử" }).ClickAsync();
        await page.GetByTestId("grade-resume").ClickAsync();
        await Expect(page).ToHaveURLAsync(orderUrl);

        await page.GotoAsync("/demo");
        await page.GetByTestId("grade-local").ClickAsync();
        await Expect(page).ToHaveURLAsync(new Regex("/hubs$"));
        await Expect(page.GetByTestId("open-TD")).ToBeVisibleAsync();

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

        await page.GetByTestId("grade-local").ClickAsync();
        await Flows.AddItemsAsync(page, "TD", ("Phở bò tái", 2));
        await CheckScreenAsync(page, page.GetByTestId("place-order"));
        var alternativePayment = page.Locator("input[value=MoMo]");
        await alternativePayment.FocusAsync();
        await Expect(alternativePayment).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("Space");
        await Expect(alternativePayment).ToBeCheckedAsync();
        await Flows.PlaceAsync(page, "CashOnDelivery");
        await CheckScreenAsync(page, page.GetByTestId("grading-switch"));

        foreach (var role in new[] { "kitchen", "admin", "shipper", "tourist" })
        {
            await SwitchAsync(page, role);
            await CheckScreenAsync(page, page.GetByTestId("grading-switch"));
        }

        await SwitchAsync(page, "admin");
        await page.SetViewportSizeAsync(360, 800);
        await page.GotoAsync("/admin/orders?status=Ready");

        var menu = page.Locator(".staff-menu-toggle");
        var navigation = page.GetByRole(AriaRole.Dialog);
        await menu.ClickAsync();
        await Expect(navigation).ToBeVisibleAsync();
        await page.Locator("#side.show").WaitForAsync();
        await page.Keyboard.PressAsync("Escape");
        await Expect(navigation).ToHaveCountAsync(0);
        await Expect(menu).ToBeFocusedAsync();
        await Expect(page.Locator(".staff-links .on")).ToHaveCountAsync(1);

        var tableFits = await page.GetByTestId("orders-table").EvaluateAsync<bool>(
            "table => table.scrollWidth <= table.clientWidth + 1");
        Assert.True(tableFits, "Order assignment should fit the viewport without scrolling sideways.");

        var denied = await page.GotoAsync("/admin/users");
        Assert.Contains("/account/denied", denied!.Url);
        Assert.Equal(403, denied.Status);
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
                var pageFits = await page.Locator("html").EvaluateAsync<bool>(
                    "root => root.scrollWidth <= root.clientWidth + 1");
                Assert.True(pageFits, $"Page overflows sideways at {page.Url} ({language}, {width}px).");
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
        await page.GetByTestId($"switch-{role}").ClickAsync();
    }
}

public sealed class GradingFactAttribute : FactAttribute
{
    public GradingFactAttribute()
    {
        if (!string.Equals(Environment.GetEnvironmentVariable("Grading__PublicRoles"), "true", StringComparison.OrdinalIgnoreCase))
            Skip = "Run with the grading demo enabled on an isolated demo database.";
    }
}
