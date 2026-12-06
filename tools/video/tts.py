import asyncio, json, pathlib, subprocess, sys
import edge_tts
from scenes import SCENES, say
VOICE = "vi-VN-NamMinhNeural"
OUT = pathlib.Path("../audio")
async def one(text, path):
    for attempt in range(4):
        try:
            await edge_tts.Communicate(say(text), VOICE, rate="+4%").save(str(path)); return
        except Exception as e:
            print("retry", e); await asyncio.sleep(2)
    raise SystemExit("tts failed")
def dur(p):
    return float(subprocess.run(["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", str(p)], capture_output=True, text=True).stdout)
async def main():
    D = {}
    for s in SCENES:
        D[s["id"]] = []
        for i, t in enumerate(s["beats"]):
            p = OUT / f"{s['id']}_{i}.mp3"
            if not p.exists() or "--force" in sys.argv:
                await one(t, p)
            D[s["id"]].append(round(dur(p), 3))
    (OUT / "durations.json").write_text(json.dumps(D, indent=1))
    tot = sum(sum(v) for v in D.values()); print("narration seconds", round(tot, 1))
asyncio.run(main())
