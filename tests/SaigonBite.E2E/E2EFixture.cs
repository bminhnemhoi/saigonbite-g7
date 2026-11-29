using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace SaigonBite.E2E;

// One Edge browser for the whole run. The app must already run at SAIGONBITE_URL (tests/run-e2e.ps1 starts it on a clean database).
public sealed class E2EFixture : IAsyncLifetime
{
    public static string BaseUrl => (Environment.GetEnvironmentVariable("SAIGONBITE_URL") ?? "http://localhost:5080").TrimEnd('/');
    public static string Artifacts => Environment.GetEnvironmentVariable("E2E_ARTIFACTS") ?? Path.Combine(AppContext.BaseDirectory, "e2e-artifacts");

    public IPlaywright Playwright { get; private set; } = null!;
    public IBrowser Browser { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        Directory.CreateDirectory(Path.Combine(Artifacts, "traces"));
        Directory.CreateDirectory(Path.Combine(Artifacts, "screens"));
        Playwright = await Microsoft.Playwright.Playwright.CreateAsync();
        Browser = await Playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Channel = Environment.GetEnvironmentVariable("E2E_BROWSER_CHANNEL") ?? "msedge",
            Headless = Environment.GetEnvironmentVariable("E2E_HEADED") != "1"
        });
    }

    public async Task DisposeAsync()
    {
        await Browser.DisposeAsync();
        Playwright.Dispose();
    }
}

[CollectionDefinition("e2e", DisableParallelization = true)]
public sealed class E2ECollection : ICollectionFixture<E2EFixture> { }

// A signed-in user in their own browser context, with a trace recorded for the test report.
public sealed class Session : IAsyncDisposable
{
    private readonly string _name;
    public IBrowserContext Context { get; }
    public IPage Page { get; }

    private Session(string name, IBrowserContext ctx, IPage page)
    {
        _name = name;
        Context = ctx;
        Page = page;
    }

    public static async Task<Session> StartAsync(E2EFixture fx, string name, string? identifier = null, string? password = null)
    {
        var ctx = await fx.Browser.NewContextAsync(new BrowserNewContextOptions { BaseURL = E2EFixture.BaseUrl, ViewportSize = new ViewportSize { Width = 1366, Height = 900 } });
        await ctx.Tracing.StartAsync(new TracingStartOptions { Screenshots = true, Snapshots = true, Title = name });
        var page = await ctx.NewPageAsync();
        page.SetDefaultTimeout(20_000);
        var s = new Session(name, ctx, page);
        if (identifier is not null) await s.SignInAsync(identifier, password!);
        return s;
    }

    public async Task SignInAsync(string identifier, string password)
    {
        await Page.GotoAsync("/account/login");
        await Page.FillAsync("#identifier", identifier);
        await Page.FillAsync("#password", password);
        await Page.ClickAsync("[data-testid=login]");
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    public Task ShotAsync(string step) =>
        Page.ScreenshotAsync(new PageScreenshotOptions { Path = Path.Combine(E2EFixture.Artifacts, "screens", $"{_name}-{step}.png"), FullPage = true });

    public async ValueTask DisposeAsync()
    {
        await Context.Tracing.StopAsync(new TracingStopOptions { Path = Path.Combine(E2EFixture.Artifacts, "traces", $"{_name}.zip") });
        await Context.DisposeAsync();
    }
}

public static class Money
{
    // "205.000đ" or "205,000 ₫" -> 205000
    public static decimal Parse(string text) => decimal.Parse(Regex.Replace(text, @"[^\d]", ""));
}
