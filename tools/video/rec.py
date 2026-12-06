"""Screencast recorder with a visible cursor, click ripples and element highlights (Playwright async + CDP)."""
import asyncio, base64, json, math, pathlib, time

CURSOR_JS = r"""
(() => {
  if (window.__sbCursor) return; window.__sbCursor = 1;
  const mk = () => {
    const st = document.createElement('style');
    st.textContent = `#__cur{position:fixed;left:0;top:0;width:34px;height:34px;margin:-4px 0 0 -4px;z-index:2147483647;pointer-events:none;transition:transform .09s ease-out;transform-origin:4px 4px}
      #__cur svg{filter:drop-shadow(0 2px 3px rgba(0,0,0,.35))}
      .__rip{position:fixed;width:12px;height:12px;margin:-6px 0 0 -6px;border-radius:50%;border:3px solid #C2410C;background:rgba(194,65,12,.18);z-index:2147483646;pointer-events:none;transition:all .55s cubic-bezier(.2,.7,.3,1);opacity:1}
      .__hl{position:absolute;border:3px solid #C2410C;border-radius:12px;box-shadow:0 0 0 6px rgba(194,65,12,.16),0 6px 24px rgba(194,65,12,.25);z-index:2147483645;pointer-events:none;opacity:0;transition:opacity .35s ease}
      html{scroll-behavior:auto}`;
    document.documentElement.appendChild(st);
    const c = document.createElement('div'); c.id = '__cur';
    c.innerHTML = '<svg width="34" height="34" viewBox="0 0 26 26"><path d="M4 3 L4 21 L9 16.5 L12.5 24 L15.6 22.6 L12.2 15.3 L19 15.3 Z" fill="#1F2933" stroke="#fff" stroke-width="1.6" stroke-linejoin="round"/></svg>';
    document.documentElement.appendChild(c);
    let p; try { p = JSON.parse(sessionStorage.__curpos || '[640,360]'); } catch { p = [640, 360]; }
    c.style.left = p[0] + 'px'; c.style.top = p[1] + 'px';
    document.addEventListener('mousemove', e => { c.style.left = e.clientX + 'px'; c.style.top = e.clientY + 'px';
      sessionStorage.__curpos = JSON.stringify([e.clientX, e.clientY]); }, true);
    document.addEventListener('mousedown', e => {
      const r = document.createElement('div'); r.className = '__rip'; r.style.left = e.clientX + 'px'; r.style.top = e.clientY + 'px';
      document.documentElement.appendChild(r);
      requestAnimationFrame(() => requestAnimationFrame(() => { r.style.width = r.style.height = '64px'; r.style.margin = '-32px 0 0 -32px'; r.style.opacity = '0'; }));
      setTimeout(() => r.remove(), 700); c.style.transform = 'scale(.82)'; }, true);
    document.addEventListener('mouseup', () => { c.style.transform = ''; }, true);
  };
  const zoom = () => { if (document.body) document.body.style.zoom = '1.3'; };
  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', () => { zoom(); mk(); }); else { zoom(); mk(); }
})();
"""

HL_JS = r"""
(all, [ms, pad]) => {
  const els = all.filter(e => e.offsetParent !== null || e.getClientRects().length);
  if (!els.length) return 0;
  const rs = els.map(e => e.getBoundingClientRect());
  const l = Math.min(...rs.map(r => r.left)), t = Math.min(...rs.map(r => r.top)),
        rr = Math.max(...rs.map(r => r.right)), b = Math.max(...rs.map(r => r.bottom));
  const d = document.createElement('div'); d.className = '__hl';
  d.style.left = (l + scrollX - pad) + 'px'; d.style.top = (t + scrollY - pad) + 'px';
  d.style.width = (rr - l + 2 * pad) + 'px'; d.style.height = (b - t + 2 * pad) + 'px';
  document.documentElement.appendChild(d);
  requestAnimationFrame(() => requestAnimationFrame(() => d.style.opacity = '1'));
  setTimeout(() => { d.style.opacity = '0'; setTimeout(() => d.remove(), 400); }, ms);
  return els.length;
}
"""


class Rec:
    def __init__(self, page, outdir):
        self.page, self.out = page, pathlib.Path(outdir)
        self.out.mkdir(parents=True, exist_ok=True)
        self.frames, self.marks, self.n = [], [], 0
        self.mouse = (640.0, 360.0)
        self.cdp = None

    async def start(self):
        self.cdp = await self.page.context.new_cdp_session(self.page)
        self.cdp.on("Page.screencastFrame", self._on)
        await self.cdp.send("Page.startScreencast", {"format": "jpeg", "quality": 92, "maxWidth": 1920, "maxHeight": 1080, "everyNthFrame": 1})

    def _on(self, p):
        self.n += 1
        f = self.out / f"f{self.n:06d}.jpg"
        f.write_bytes(base64.b64decode(p["data"]))
        self.frames.append((p["metadata"].get("timestamp") or time.time(), f.name))
        asyncio.ensure_future(self.cdp.send("Page.screencastFrameAck", {"sessionId": p["sessionId"]}))

    async def stop(self):
        await self.cdp.send("Page.stopScreencast")
        await asyncio.sleep(0.3)

    def mark(self, **kw):
        kw["t"] = time.time(); self.marks.append(kw)

    def save(self):
        (self.out / "frames.json").write_text(json.dumps({"frames": self.frames, "marks": self.marks}), encoding="utf-8")

    # ---- motion helpers
    async def nudge(self):
        """force a frame (screencast only sends frames on change)"""
        x, y = self.mouse
        await self.page.mouse.move(x + 1, y); await self.page.mouse.move(x, y)

    async def move_to(self, x, y, speed=1.0):
        x0, y0 = self.mouse
        d = math.hypot(x - x0, y - y0)
        steps = max(8, int(d / 18 / speed))
        for i in range(1, steps + 1):
            k = i / steps; k = k * k * (3 - 2 * k)          # ease in-out
            await self.page.mouse.move(x0 + (x - x0) * k, y0 + (y - y0) * k)
            await asyncio.sleep(0.012)
        self.mouse = (x, y)

    async def scroll_to(self, sel, block="center", wait=0.9):
        await self.page.locator(sel).first.evaluate(f"e => e.scrollIntoView({{behavior: 'smooth', block: '{block}'}})")
        await asyncio.sleep(wait)

    async def scroll_top(self, wait=0.8):
        await self.page.evaluate("window.scrollTo({top: 0, behavior: 'smooth'})"); await asyncio.sleep(wait)

    async def point(self, sel, scroll=True):
        loc = self.page.locator(sel).first
        if scroll:
            vis = await loc.evaluate("e => { const r = e.getBoundingClientRect(); return r.top > 70 && r.bottom < innerHeight - 20; }")
            if not vis:
                await self.scroll_to(sel)
        b = await loc.bounding_box()
        await self.move_to(b["x"] + b["width"] / 2, b["y"] + b["height"] / 2)
        return loc

    async def click(self, sel, wait_load=True, pause=0.25):
        await self.point(sel)
        await asyncio.sleep(pause)
        if wait_load:
            try:
                async with self.page.expect_navigation(wait_until="load", timeout=8000):
                    await self.page.mouse.down(); await asyncio.sleep(0.08); await self.page.mouse.up()
            except Exception as e:
                print("  (no navigation after click on", sel, ")")
            try:
                await self.page.wait_for_load_state("networkidle", timeout=15000)
            except Exception:
                pass
        else:
            await self.page.mouse.down(); await asyncio.sleep(0.08); await self.page.mouse.up()
        await asyncio.sleep(0.35)

    async def type(self, sel, text, clear=True):
        await self.click(sel, wait_load=False)
        if clear:
            await self.page.keyboard.press("Control+A"); await self.page.keyboard.press("Delete")
        await self.page.keyboard.type(text, delay=75)
        await asyncio.sleep(0.2)

    async def hl(self, sel, ms=2200, pad=6, scroll=True, wait=None):
        if await self.page.locator(sel).count() == 0:
            print("  ! highlight found nothing:", sel); await asyncio.sleep(0.3); return
        if scroll:
            loc = self.page.locator(sel).first
            vis = await loc.evaluate("e => { const r = e.getBoundingClientRect(); return r.top > 70 && r.bottom < innerHeight - 10; }")
            if not vis:
                await self.scroll_to(sel)
        n = await self.page.locator(sel).evaluate_all(HL_JS, [ms, pad])
        if not n:
            print("  ! highlight found nothing:", sel)
        await asyncio.sleep(wait if wait is not None else ms / 1000 + 0.2)
