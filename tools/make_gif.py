"""
Frames saved by the build (-recordFrames, -recordEvery 4: one saved frame = 4/60 game seconds)
-> README animation and a film strip for the report.
  python tools/make_gif.py <frames dir>
"""
import sys
from pathlib import Path

from PIL import Image, ImageDraw

SECONDS_PER_FRAME = 4 / 60
src = sorted(Path(sys.argv[1]).glob("frame_*.png"))
out = Path("docs/week10/images")
out.mkdir(parents=True, exist_ok=True)

frames = [Image.open(p).convert("RGB") for p in src]
small = [f.resize((480, 270)) for f in frames[:240]]
small[0].save(out / "pong_ann.gif", save_all=True, append_images=small[1:], duration=66, loop=0, optimize=True)

picks = [0, 30, 60, 120, 180, len(frames) - 1]
w, h = 400, 225
strip = Image.new("RGB", (3 * w + 40, 2 * (h + 26) + 10), (255, 255, 255))
draw = ImageDraw.Draw(strip)
for k, i in enumerate(picks):
    x, y = 10 + (k % 3) * (w + 10), 5 + (k // 3) * (h + 26)
    strip.paste(frames[i].resize((w, h)), (x, y))
    draw.text((x + 4, y + h + 5), f"t = {i * SECONDS_PER_FRAME:.0f} s", fill=(30, 30, 30))
strip.save(out / "pong_filmstrip.png")
print((out / "pong_ann.gif").stat().st_size // 1024, "KB")
