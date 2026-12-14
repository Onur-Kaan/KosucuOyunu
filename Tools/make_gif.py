"""
Assembles Logs/gif_frames/*.png (written by Kosucu > 7 Capture Screenshots) into docs/images/gameplay.gif.
Run:  python Tools/make_gif.py
"""
import glob
import os

from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
frames = [Image.open(p).convert("RGB") for p in sorted(glob.glob(os.path.join(ROOT, "Logs", "gif_frames", "*.png")))]
if not frames:
    raise SystemExit("no frames: run Kosucu > 7 Capture Screenshots first")

# One shared adaptive palette keeps colours stable between frames.
palette = frames[len(frames) // 2].quantize(colors=128, method=Image.Quantize.MEDIANCUT)
frames = [f.quantize(palette=palette, dither=Image.Dither.NONE) for f in frames]

out = os.path.join(ROOT, "docs", "images", "gameplay.gif")
frames[0].save(out, save_all=True, append_images=frames[1:], duration=66, loop=0, optimize=True)
print("saved", out, len(frames), "frames", os.path.getsize(out) // 1024, "KB")
