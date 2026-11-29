"""Evidence images for report section 3.4 from real test output.

  python evidence_shots.py <evidence_dir>

<evidence_dir> must hold unit-console.txt, unit.html (VSTest html logger) and e2e-console.txt.
The console logs are drawn as a terminal window (Cascadia Mono, the colours dotnet test uses) without
editing the lines; the HTML report is opened in Edge with its result list expanded.
"""
import html
import pathlib
import sys

from playwright.sync_api import sync_playwright

EV = pathlib.Path(sys.argv[1])
PROMPT = "PS D:\\saigonbite-g7>"


def colour(line):
    e = html.escape(line)
    s = line.strip()
    if s.startswith("Passed ") or s.startswith("Passed!"):
        e = e.replace("Passed", '<span class="ok">Passed</span>', 1)
    if s.startswith(("Test Run Successful", "Passed:", "Total tests:")):
        e = f'<span class="ok">{e}</span>'
    if s.startswith(("1/4", "2/4", "3/4", "4/4")):
        e = f'<span class="step">{e}</span>'
    return e


def terminal(title, command, lines, out_png, width=1320):
    page = f"""<!doctype html><html><head><meta charset="utf-8"><style>
    body{{margin:0;background:#0c0c0c}}
    .bar{{height:34px;background:#1f1f1f;display:flex;align-items:flex-end;padding-left:8px;font:12px 'Segoe UI',Arial;color:#fff}}
    .tab{{background:#0c0c0c;padding:7px 14px 8px;border-radius:6px 6px 0 0;min-width:190px}}
    .ctl{{margin-left:auto;align-self:center;color:#bbb;font-size:13px;letter-spacing:22px;padding-right:4px}}
    pre{{margin:0;padding:10px 12px 14px;font:13px/1.42 'Cascadia Mono',Consolas,monospace;color:#cccccc;white-space:pre-wrap}}
    .ok{{color:#16c60c}} .step{{color:#3a96dd}} .cmd{{color:#f9f1a5}}
    </style></head><body><div class="bar"><div class="tab">{html.escape(title)}</div><div class="ctl">&#8211; &#9744; &#10005;</div></div>
    <pre>{PROMPT} <span class="cmd">{html.escape(command)}</span>
{chr(10).join(colour(l) for l in lines)}
{PROMPT} </pre></body></html>"""
    tmp = out_png.with_suffix(".tmp.html")
    tmp.write_text(page, encoding="utf-8")
    with sync_playwright() as p:
        b = p.chromium.launch(channel="msedge")
        pg = b.new_page(viewport={"width": width, "height": 400}, device_scale_factor=2)
        pg.goto(tmp.as_uri())
        pg.screenshot(path=str(out_png), full_page=True)
        b.close()
    tmp.unlink()


def log(name):
    return (EV / name).read_text(encoding="utf-8-sig", errors="replace").splitlines()


unit = [l.rstrip() for l in log("unit-console.txt")]
# a terminal window shows the end of the run: the last 44 lines, unchanged
terminal("Windows PowerShell", 'dotnet test tests\\SaigonBite.Tests --logger "console;verbosity=normal"',
         unit[-44:], EV / "evidence-unit-console.png")

e2e = [l.rstrip() for l in log("e2e-console.txt") if l.strip()]
terminal("Windows PowerShell", "powershell -File tests\\run-e2e.ps1", e2e, EV / "evidence-e2e-console.png")

with sync_playwright() as p:
    b = p.chromium.launch(channel="msedge")
    pg = b.new_page(viewport={"width": 1180, "height": 1500}, device_scale_factor=2)
    pg.goto((EV / "unit.html").as_uri())
    pg.evaluate("document.querySelectorAll('details').forEach(d => d.open = true)")
    pg.wait_for_timeout(300)
    pg.screenshot(path=str(EV / "evidence-unit-html.png"), full_page=False)
    b.close()
print("done:", [p.name for p in EV.glob("evidence-*.png")])
