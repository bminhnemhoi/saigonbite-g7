"""Commit history of main for report section 3.1, drawn from git itself (git shortlog and git log), in the same
terminal style as the test evidence. GitHub's own pages are not scraped.

  python github_shot.py <out.png> [ref] [max_commits]      (run inside the repository)
"""
import html
import pathlib
import subprocess
import sys

from playwright.sync_api import sync_playwright

OUT = pathlib.Path(sys.argv[1])
REF = sys.argv[2] if len(sys.argv) > 2 else "HEAD"
N = int(sys.argv[3]) if len(sys.argv) > 3 else 40


def git(*args):
    return subprocess.run(["git", *args], capture_output=True, text=True, encoding="utf-8").stdout.rstrip()


blocks = [("git shortlog -sn " + REF, git("shortlog", "-sn", REF)),
          (f"git log --format=\"%h %as %<(14,trunc)%an %s\" -{N} {REF}",
           git("log", f"-{N}", "--format=%h %as %<(14,trunc)%an %<(88,trunc)%s", REF))]
body = ""
for cmd, out in blocks:
    body += f'<span class="cmd">PS D:\\saigonbite-g7&gt; {html.escape(cmd)}</span>\n{html.escape(out)}\n\n'
page = f"""<!doctype html><html><head><meta charset="utf-8"><style>
body{{margin:0;background:#0c0c0c}}
.bar{{height:34px;background:#1f1f1f;display:flex;align-items:flex-end;padding-left:8px;font:12px 'Segoe UI',Arial;color:#fff}}
.tab{{background:#0c0c0c;padding:7px 14px 8px;border-radius:6px 6px 0 0;min-width:190px}}
pre{{margin:0;padding:10px 12px 14px;font:13px/1.42 'Cascadia Mono',Consolas,monospace;color:#cccccc;white-space:pre}}
.cmd{{color:#f9f1a5}}
</style></head><body><div class="bar"><div class="tab">Windows PowerShell</div></div><pre>{body}PS D:\\saigonbite-g7&gt; </pre></body></html>"""
tmp = OUT.with_suffix(".tmp.html"); tmp.write_text(page, encoding="utf-8")
with sync_playwright() as p:
    b = p.chromium.launch(channel="msedge")
    pg = b.new_page(viewport={"width": 1180, "height": 400}, device_scale_factor=2)
    pg.goto(tmp.as_uri()); pg.screenshot(path=str(OUT), full_page=True); b.close()
tmp.unlink()
print("saved", OUT)
