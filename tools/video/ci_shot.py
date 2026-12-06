import asyncio
from playwright.async_api import async_playwright
async def main():
    async with async_playwright() as p:
        b = await p.chromium.launch(channel="msedge")
        pg = await b.new_page(viewport={"width": 1440, "height": 900}, device_scale_factor=1.5, color_scheme="light")
        await pg.goto("https://github.com/bminhnemhoi/saigonbite-g7/actions/runs/47488836367", wait_until="networkidle", timeout=90000)
        await pg.screenshot(path="../shots/ci.png")
        print(await pg.title())
        await pg.goto("https://github.com/bminhnemhoi/saigonbite-g7/releases/tag/v1.1.0", wait_until="networkidle", timeout=90000)
        await pg.screenshot(path="../shots/release.png"); print(await pg.title())
        await b.close()
asyncio.run(main())
