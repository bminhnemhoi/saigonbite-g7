"""Short live recording of the Azure grading page for scene s14."""
import asyncio, json, time
from playwright.async_api import async_playwright
from rec import Rec, CURSOR_JS
D = json.load(open("../audio/durations.json"))
async def main():
    async with async_playwright() as p:
        b = await p.chromium.launch(channel="msedge")
        c = await b.new_context(base_url="https://saigonbite-g7.azurewebsites.net", viewport={"width": 1920, "height": 1080})
        await c.add_init_script(CURSOR_JS)
        pg = await c.new_page(); r = Rec(pg, "../rec/azure")
        await pg.goto("/demo", wait_until="networkidle", timeout=90000)
        await r.start(); await r.nudge()
        r.mark(scene="s14", ev="start"); await asyncio.sleep(0.6)
        r.mark(scene="s14", beat=0, ev="beat"); t0 = time.time()
        await r.hl("[data-testid=grade-local], [data-testid=grade-tourist]", 2200)
        for sel in ["[data-testid=grade-kitchen]", "[data-testid=grade-admin]", "[data-testid=grade-shipper]"]:
            if await pg.locator(sel).count(): await r.point(sel); await asyncio.sleep(0.6)
        await r.hl("[data-testid=grade-revenue], [data-testid=grade-utilization], [data-testid=grade-hubs]", 2000)
        left = t0 + D["s14"][0] + 0.5 - time.time()
        if left > 0: await asyncio.sleep(left)
        await asyncio.sleep(0.3); r.mark(scene="s14", ev="end")
        await r.stop(); r.save(); await b.close()
asyncio.run(main())
