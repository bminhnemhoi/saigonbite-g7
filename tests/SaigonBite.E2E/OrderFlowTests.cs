using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace SaigonBite.E2E;

// Tier 4 (c), NFR7: core workflows of UC1 driven through a real browser (owner of UC1 flows: 524H0055).
[Collection("e2e")]
public class OrderFlowTests
{
    private readonly E2EFixture _fx;
    public OrderFlowTests(E2EFixture fx) => _fx = fx;

    [Fact(DisplayName = "E2E-01 Local customer orders the specification example with COD: 205,000")]
    public async Task E2E01_LocalOrderCod()
    {
        await using var s = await Session.StartAsync(_fx, "E2E-01", Accounts.LocalPhone, Accounts.CustomerPassword);
        await Flows.AddItemsAsync(s.Page, "TD", ("Phở bò tái", 2), ("Gỏi cuốn tôm thịt", 1), ("Bánh mì thịt nướng", 1));

        // BR13: Apple Pay and PayPal are locked for a Local Customer.
        await Expect(s.Page.Locator(".pay[data-method=ApplePay] input")).ToBeDisabledAsync();
        await Expect(s.Page.Locator(".pay[data-method=PayPal] input")).ToBeDisabledAsync();
        Assert.Equal(200_000m, Money.Parse(await s.Page.TextContentAsync("[data-testid=S]") ?? ""));
        Assert.Equal(20_000m, Money.Parse(await s.Page.TextContentAsync("[data-testid=Q]") ?? ""));
        Assert.Equal(25_000m, Money.Parse(await s.Page.TextContentAsync("[data-testid=D]") ?? ""));
        Assert.Equal(205_000m, Money.Parse(await s.Page.TextContentAsync("[data-testid=total]") ?? ""));
        await s.ShotAsync("checkout");

        await Flows.PlaceAsync(s.Page, "CashOnDelivery");
        await Expect(s.Page.Locator("[data-testid=status]")).ToHaveTextAsync("Đã đặt");
        Assert.Equal(205_000m, Money.Parse(await s.Page.TextContentAsync("[data-testid=total]") ?? ""));
        await s.ShotAsync("tracking");
    }

    [Fact(DisplayName = "E2E-02 Foreign tourist pays with PayPal sandbox: 269,000 with voucher, rain and free delivery")]
    public async Task E2E02_TouristPayPal()
    {
        await using var admin = await Session.StartAsync(_fx, "E2E-02-admin", Accounts.Admin, Accounts.AdminPassword);
        await SetRainAsync(admin.Page, true);
        try
        {
            await using var s = await Session.StartAsync(_fx, "E2E-02", Accounts.TouristEmail, Accounts.CustomerPassword);
            await Flows.AddItemsAsync(s.Page, "TD", ("Poke cá hồi", 2), ("Salad gà nướng", 1), ("Nước cam tươi", 1));
            const string deliveryNote = "Lobby desk";
            await s.Page.FillAsync("input[name=addressNote]", deliveryNote);
            await s.Page.FillAsync("[data-testid=voucher-input]", "WELCOME10");
            await s.Page.ClickAsync("[data-testid=voucher-apply]");
            await s.Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

            await Expect(s.Page.Locator("input[name=addressNote]")).ToHaveValueAsync(deliveryNote);
            await Expect(s.Page.Locator(".pay[data-method=MoMo] input")).ToBeDisabledAsync();   // BR13
            Assert.Equal(28_800m, Money.Parse(await s.Page.TextContentAsync("[data-testid=V]") ?? ""));
            Assert.Equal(0m, Money.Parse(await s.Page.TextContentAsync("[data-testid=D]") ?? ""));       // BR6
            Assert.Equal(10_000m, Money.Parse(await s.Page.TextContentAsync("[data-testid=R2]") ?? ""));  // BR5
            Assert.Equal(269_000m, Money.Parse(await s.Page.TextContentAsync("[data-testid=total]") ?? ""));
            await s.ShotAsync("checkout");

            await Flows.PlaceAsync(s.Page, "PayPal");
            await ApprovePayPalAsync(s.Page);
            await Expect(s.Page.Locator("[data-testid=paypal-done]")).ToBeVisibleAsync();
            Assert.False(string.IsNullOrWhiteSpace(await s.Page.TextContentAsync("[data-testid=capture-id]")));
            await s.ShotAsync("paid");
        }
        finally
        {
            await SetRainAsync(admin.Page, false);
        }
    }

    [Fact(DisplayName = "E2E-03 Kitchen staff confirm, prepare and mark the order ready; the customer sees it")]
    public async Task E2E03_KitchenFlow()
    {
        await using var c = await Session.StartAsync(_fx, "E2E-03-customer", Accounts.LocalPhone, Accounts.CustomerPassword);
        var (code, url) = await Flows.PlaceLocalExampleAsync(c.Page);
        await using var k = await Session.StartAsync(_fx, "E2E-03", Accounts.KitchenTd, Accounts.StaffPassword);
        await Flows.KitchenMoveAsync(k.Page, code, "confirm", "prepare", "ready");
        await Expect(k.Page.Locator($".kcol[data-col=Ready] [data-order={code}]")).ToBeVisibleAsync();
        await k.ShotAsync("board");
        await c.Page.GotoAsync(url);
        await Expect(c.Page.Locator("[data-testid=status]")).ToHaveTextAsync("Chờ shipper");
    }

    [Fact(DisplayName = "E2E-04 Admin assigns a shipper; the shipper confirms the cash and delivers the COD order")]
    public async Task E2E04_ShipperCod()
    {
        await using var c = await Session.StartAsync(_fx, "E2E-04-customer", Accounts.LocalPhone, Accounts.CustomerPassword);
        var (code, url) = await Flows.PlaceLocalExampleAsync(c.Page);
        await using (var k = await Session.StartAsync(_fx, "E2E-04-kitchen", Accounts.KitchenTd, Accounts.StaffPassword))
            await Flows.KitchenMoveAsync(k.Page, code, "confirm", "prepare", "ready");

        await using (var a = await Session.StartAsync(_fx, "E2E-04-admin", Accounts.Admin, Accounts.AdminPassword))
        {
            await a.Page.GotoAsync("/admin/orders?status=Ready");
            await a.Page.SelectOptionAsync($"tr[data-order={code}] select", new SelectOptionValue { Label = "Phạm Văn An" });
            await a.Page.ClickAsync($"[data-testid=assign-{code}]");
            await a.Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        }

        await using var sh = await Session.StartAsync(_fx, "E2E-04", Accounts.ShipperAn, Accounts.StaffPassword);
        await sh.Page.ClickAsync($"[data-testid=pickup-{code}]");
        await sh.Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await Expect(sh.Page.Locator($"[data-testid=deliver-{code}]")).ToBeDisabledAsync();   // BR14: cash first
        await sh.Page.ClickAsync($"[data-testid=cash-{code}]");
        await sh.Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await sh.Page.ClickAsync($"[data-testid=deliver-{code}]");
        await sh.Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await sh.ShotAsync("delivered");

        await c.Page.GotoAsync(url);
        await Expect(c.Page.Locator("[data-testid=status]")).ToHaveTextAsync("Đã giao");
        await Expect(c.Page.Locator("[data-testid=payment-status]")).ToHaveTextAsync("Đã thanh toán");
    }

    [Fact(DisplayName = "E2E-05 An invalid transition is rejected by the server: cancel after the kitchen started cooking (BR15)")]
    public async Task E2E05_InvalidTransition()
    {
        await using var c = await Session.StartAsync(_fx, "E2E-05", Accounts.LocalPhone, Accounts.CustomerPassword);
        var (code, _) = await Flows.PlaceLocalExampleAsync(c.Page);
        await Expect(c.Page.Locator("[data-testid=cancel-order]")).ToBeVisibleAsync();   // page opened while Placed

        await using (var k = await Session.StartAsync(_fx, "E2E-05-kitchen", Accounts.KitchenTd, Accounts.StaffPassword))
            await Flows.KitchenMoveAsync(k.Page, code, "confirm", "prepare");

        c.Page.Dialog += async (_, d) => await d.AcceptAsync();
        await c.Page.ClickAsync("[data-testid=cancel-order]");   // stale button: the order is Preparing now
        await c.Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await Expect(c.Page.Locator("[data-testid=error]")).ToContainTextAsync("Không được chuyển đơn từ");
        await Expect(c.Page.Locator("[data-testid=error]")).Not.ToContainTextAsync("BR15");
        await Expect(c.Page.Locator("[data-testid=status]")).ToHaveTextAsync("Đang nấu");
        await c.ShotAsync("rejected");
    }

    private static async Task SetRainAsync(IPage admin, bool on)
    {
        await admin.GotoAsync("/admin");
        var isOn = (await admin.TextContentAsync("[data-testid=rain-state]"))!.Trim() is "On" or "Đang bật";
        if (isOn != on)
        {
            await admin.ClickAsync("[data-testid=rain-toggle]");
            await admin.WaitForLoadStateAsync(LoadState.NetworkIdle);
        }
    }

    // Simulated approval page when the app has no sandbox keys; the real PayPal sandbox page otherwise
    // (needs PAYPAL_BUYER_EMAIL / PAYPAL_BUYER_PASSWORD of a sandbox personal account).
    private static async Task ApprovePayPalAsync(IPage page)
    {
        if (page.Url.Contains("/checkout/paypal/simulate"))
        {
            await page.ClickAsync("[data-testid=paypal-approve]");
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            return;
        }
        var email = Environment.GetEnvironmentVariable("PAYPAL_BUYER_EMAIL") ?? throw new InvalidOperationException("Set PAYPAL_BUYER_EMAIL for the live sandbox run.");
        var password = Environment.GetEnvironmentVariable("PAYPAL_BUYER_PASSWORD") ?? throw new InvalidOperationException("Set PAYPAL_BUYER_PASSWORD.");
        page.SetDefaultTimeout(60_000);
        await page.FillAsync("#email", email);
        if (await page.Locator("#btnNext").IsVisibleAsync()) await page.ClickAsync("#btnNext");
        await page.FillAsync("#password", password);
        await page.ClickAsync("#btnLogin");
        await page.ClickAsync("[data-testid=submit-button-initial], #payment-submit-btn");
        await page.WaitForURLAsync(u => u.Contains("/checkout/paypal/done"), new PageWaitForURLOptions { Timeout = 60_000 });
    }
}
