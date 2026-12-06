# Final demo video

Scripts that produced `TeamG7_Final_Demo.mp4` (9:10, 1080p, Vietnamese narration, burned-in subtitles).

1. `start-app.ps1` starts release v1.1.0 on a fresh database with the grading page and the 15:00 demo clock.
2. `record.py` / `rec.py` record each scene with Playwright (Edge, 1920×1080); `azure_rec.py` and `ci_shot.py` capture the live
   site and the GitHub Actions run.
3. `tts.py` makes the narration with edge-tts (`vi-VN-NamMinhNeural`, synthetic voice – declared in the AI log).
4. `build.py` (with `gfx.py`, `scenes.py`) draws the cards and lower thirds, times each clip to its narration and joins
   everything with ffmpeg (loudness -16 LUFS).

Environment: `SB_REPO` (repository, default: this checkout), `SB_VIDEO_ASSETS` (VNPay evidence screenshots),
`SB_VIDEO_OUT` (work folder). Requires ffmpeg, Python with playwright, edge-tts and Pillow.
