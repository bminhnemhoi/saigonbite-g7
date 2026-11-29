using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace SaigonBite.E2E;

// Tier 4 (c), NFR7: reports R1, R2 and the dashboard agree for the same filter (FR25, FR26, FR37),
// and UC2 hub CRUD works end to end (owner 524H0169).
[Collection("e2e")]
public class AdminTests
{
    private readonly E2EFixture _fx;
    public AdminTests(E2EFixture fx) => _fx = fx;

    private static async Task<decimal> NumberAsync(IPage page, string selector) => Money.Parse(await page.TextContentAsync(selector) ?? "0");

    [Fact(DisplayName = "E2E-06 R1 Revenue: method rows add up to the total, and the dashboard shows the same revenue")]
    public async Task E2E06_RevenueReport()
    {
        await using var a = await Session.StartAsync(_fx, "E2E-06", Accounts.Admin, Accounts.AdminPassword);
        await a.Page.GotoAsync("/admin/reports/revenue");
        var revenue = await NumberAsync(a.Page, "[data-testid=r1-revenue]");
        var rows = await a.Page.Locator("[data-testid=r1-method] tbody tr td:nth-child(3)").AllTextContentsAsync();
        Assert.True(revenue > 0);
        Assert.Equal(revenue, rows.Sum(Money.Parse));
        await a.ShotAsync("r1");

        var from = await a.Page.InputValueAsync("input[name=from]");
        var to = await a.Page.InputValueAsync("input[name=to]");
        await a.Page.GotoAsync($"/admin?from={from}&to={to}");
        Assert.Equal(revenue, await NumberAsync(a.Page, "[data-testid=kpi-revenue]"));
        Assert.Equal(await NumberAsync(a.Page, "[data-testid=kpi-orders]"), await GetR1OrdersAsync(a.Page, from, to));
        await a.ShotAsync("dashboard");
    }

    [Fact(DisplayName = "E2E-07 R2 Hub utilization: average preparation time equals the dashboard; inactive hub kept (A-07)")]
    public async Task E2E07_UtilizationReport()
    {
        await using var a = await Session.StartAsync(_fx, "E2E-07", Accounts.Admin, Accounts.AdminPassword);
        await a.Page.GotoAsync("/admin/reports/utilization");
        var prep = (await a.Page.TextContentAsync("[data-testid=r2-prep]"))!.Split(' ')[0];
        await Expect(a.Page.Locator("[data-testid=r2-table] tr[data-hub=GV]")).ToBeVisibleAsync();
        await Expect(a.Page.Locator("[data-testid=r2-table] tr[data-hub=D1]")).ToContainTextAsync("92%");
        await a.ShotAsync("r2");

        var from = await a.Page.InputValueAsync("input[name=from]");
        var to = await a.Page.InputValueAsync("input[name=to]");
        await a.Page.GotoAsync($"/admin?from={from}&to={to}");
        Assert.Equal(prep, (await a.Page.TextContentAsync("[data-testid=kpi-prep]"))!.Trim().Split(' ')[0]);
        await Expect(a.Page.Locator("[data-testid=live-load] [data-hub=D1]")).ToContainTextAsync("92%");
    }

    [Fact(DisplayName = "E2E-08 UC2 hub CRUD: create, edit capacity, deactivate; a busy hub cannot be deactivated (A-07)")]
    public async Task E2E08_HubCrud()
    {
        await using var a = await Session.StartAsync(_fx, "E2E-08", Accounts.Admin, Accounts.AdminPassword);
        var code = "T" + DateTime.UtcNow.ToString("mmss");

        await a.Page.GotoAsync("/admin/hubs/new");
        await a.Page.FillAsync("input[name=Code]", code);
        await a.Page.FillAsync("input[name=Name]", $"Hub {code} · Nhà Bè");
        await a.Page.FillAsync("input[name=District]", "Nhà Bè");
        await a.Page.FillAsync("input[name=Address]", "12 Nguyễn Hữu Thọ, Phước Kiển");
        await a.Page.FillAsync("[data-testid=capacity]", "0");
        await a.Page.CheckAsync("input[name=BrandIds] >> nth=0");
        await a.Page.ClickAsync("[data-testid=save-hub]");
        await Expect(a.Page.Locator("[data-testid=error]")).ToHaveTextAsync("Kitchen capacity must be a positive whole number of concurrent orders.");

        await a.Page.FillAsync("[data-testid=capacity]", "12");
        await a.Page.ClickAsync("[data-testid=save-hub]");
        await a.Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await Expect(a.Page.Locator("[data-testid=hub-load]")).ToHaveTextAsync("0%");

        await a.Page.FillAsync("[data-testid=capacity]", "15");
        await a.Page.ClickAsync("[data-testid=save-hub]");
        await a.Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await Expect(a.Page.Locator("[data-testid=capacity]")).ToHaveValueAsync("15");

        await a.Page.ClickAsync("[data-testid=deactivate]");
        await a.Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await a.Page.GotoAsync("/admin/hubs");
        await Expect(a.Page.Locator($"tr[data-hub={code}]")).ToContainTextAsync("Inactive");
        await a.ShotAsync("hubs");

        await a.Page.ClickAsync("[data-testid=edit-D1]");
        await a.Page.ClickAsync("[data-testid=deactivate]");
        await a.Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await Expect(a.Page.Locator("[data-testid=error]")).ToContainTextAsync("active order(s)");
        await Expect(a.Page.Locator("[data-testid=error]")).Not.ToContainTextAsync("A-07");
    }

    private static async Task<decimal> GetR1OrdersAsync(IPage page, string from, string to)
    {
        var url = page.Url;
        await page.GotoAsync($"/admin/reports/revenue?from={from}&to={to}");
        var orders = Money.Parse(await page.TextContentAsync("[data-testid=r1-orders]") ?? "0");
        await page.GotoAsync(url);
        return orders;
    }
}
