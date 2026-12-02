"""Put each Unity screenshot next to the HTML5 reference shot of the same state.

    python Tools/Reference/side_by_side.py <shots dir>

Reads unity-<name>-<size>.png and html5-<name>-<size>.png, writes compare-<name>-<size>.png (Unity left, HTML5 right).
"""
import glob
import os
import sys

from PIL import Image, ImageDraw

folder = sys.argv[1] if len(sys.argv) > 1 else "Logs/shots"
for u in sorted(glob.glob(os.path.join(folder, "unity-*.png"))):
    h = u.replace(os.sep + "unity-", os.sep + "html5-")
    if not os.path.exists(h):
        continue
    a, b = Image.open(u).convert("RGB"), Image.open(h).convert("RGB")
    gap, label = 24, 56
    out = Image.new("RGB", (a.width + b.width + gap, max(a.height, b.height) + label), (40, 32, 24))
    out.paste(a, (0, label))
    out.paste(b, (a.width + gap, label))
    d = ImageDraw.Draw(out)
    d.text((20, 16), "Unity", fill=(246, 239, 226))
    d.text((a.width + gap + 20, 16), "HTML5 v9.1 (reference)", fill=(246, 239, 226))
    name = os.path.basename(u).replace("unity-", "compare-")
    out.save(os.path.join(folder, name))
    print(os.path.join(folder, name))
