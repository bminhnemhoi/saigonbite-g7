using Microsoft.Playwright;

namespace SaigonBite.E2E;

// UI steps shared by several tests. Selectors use data-testid / data-* attributes, not visible text,
// so the tests pass in Vietnamese and English.
public static class Flows
{
    public static async Task AddItemsAsync(IPage page, string hubCode, params (string Item, int Times)[] items)
    {
        await page.GotoAsync("/hubs");
        await page.ClickAsync($"[data-testid=open-{hubCode}]");
        foreach (var (item, times) in items)
            for (var i = 0; i < times; i++)
            {
                await page.ClickAsync($".dish[data-item='{item}'] button");
                await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            }
        await page.ClickAsync("[data-testid=go-checkout]");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    public static async Task<string> PlaceAsync(IPage page, string method)
    {
        await page.ClickAsync($".pay[data-method={method}] label");
        await page.ClickAsync("[data-testid=place-order]");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        return page.Url;
    }

    // The worked example of the specification: 2 phở bò tái, 1 gỏi cuốn, 1 bánh mì at Hub TD, Landmark 81 (3.2 km).
    public static async Task<(string Code, string Url)> PlaceLocalExampleAsync(IPage page, string method = "CashOnDelivery")
    {
        await AddItemsAsync(page, "TD", ("Phở bò tái", 2), ("Gỏi cuốn tôm thịt", 1), ("Bánh mì thịt nướng", 1));
        var url = await PlaceAsync(page, method);
        return ((await page.TextContentAsync("h1 .mono"))!.Trim(), url);
    }

    public static async Task KitchenMoveAsync(IPage kitchen, string code, params string[] steps)
    {
        foreach (var step in steps)
        {
            await kitchen.GotoAsync("/kitchen");
            await kitchen.ClickAsync($"[data-testid={step}-{code}]");
            await kitchen.WaitForLoadStateAsync(LoadState.NetworkIdle);
        }
    }
}
