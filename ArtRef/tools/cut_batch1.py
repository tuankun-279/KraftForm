"""Cut ChatGPT art batch 1 (chatgpt-art-pipeline) into Unity sprites.

    python ArtRef/tools/cut_batch1.py [--preview]

Inputs (gitignored raw downloads): ArtRef/raw1_kraft_tile.png, raw2_paper_kit.png, raw3_cranes.png, raw4_board_kit.png.
Objects sit on a solid magenta (#FF00FF) background: the key is removed with a soft distance-to-magenta alpha,
specks are dropped with connected components, and each object is cropped to its own PNG. Sprites the game tints by
theme role are turned into white masks with their shading kept in the alpha-weighted luminance (--white).
Outputs go straight into the Unity art folders; a contact sheet goes to ArtRef/tools/out/contact_batch1.png.
"""
import os
import sys

import numpy as np
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
ART = os.path.join(ROOT, "ArtRef")
UI = os.path.join(ROOT, "Assets", "Game", "Art", "UI")
BOARD = os.path.join(ROOT, "Assets", "Game", "Art", "Board")
OUT = os.path.join(ART, "tools", "out")


def load(name):
    p = os.path.join(ART, name)
    if not os.path.exists(p):
        print("missing", p)
        return None
    return np.asarray(Image.open(p).convert("RGB")).astype(np.float32) / 255.0


def key_magenta(rgb, soft=0.18, hard=0.08):
    """Alpha from the distance to pure magenta; spill (pink fringe) is pulled back toward neutral."""
    mag = np.array([1.0, 0.0, 1.0], dtype=np.float32)
    d = np.sqrt(((rgb - mag) ** 2).sum(-1)) / np.sqrt(3)
    a = np.clip((d - hard) / (soft - hard), 0, 1)
    # despill: where green is far below red and blue, lift green
    spill = np.clip(np.minimum(rgb[..., 0], rgb[..., 2]) - rgb[..., 1], 0, 1) * (1 - a)
    out = rgb.copy()
    out[..., 1] += spill * 0.5
    return np.clip(out, 0, 1), a


def components(alpha, min_area=400):
    """Bounding boxes of connected opaque regions (4-connected flood fill), largest first per row order."""
    h, w = alpha.shape
    mask = alpha > 0.5
    seen = np.zeros_like(mask)
    boxes = []
    for y in range(0, h, 2):
        for x in range(0, w, 2):
            if not mask[y, x] or seen[y, x]:
                continue
            stack = [(y, x)]
            seen[y, x] = True
            y0 = y1 = y
            x0 = x1 = x
            n = 0
            while stack:
                cy, cx = stack.pop()
                n += 1
                y0, y1, x0, x1 = min(y0, cy), max(y1, cy), min(x0, cx), max(x1, cx)
                for ny, nx in ((cy + 1, cx), (cy - 1, cx), (cy, cx + 1), (cy, cx - 1)):
                    if 0 <= ny < h and 0 <= nx < w and mask[ny, nx] and not seen[ny, nx]:
                        seen[ny, nx] = True
                        stack.append((ny, nx))
            if n >= min_area:
                boxes.append((y0, x0, y1 + 1, x1 + 1, n))
    # reading order: rows (by top), then left to right
    boxes.sort(key=lambda b: (round(b[0] / 120), b[1]))
    return boxes


def save(rgb, a, path, white=False, pad=2):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    if white:
        lum = (rgb * [0.299, 0.587, 0.114]).sum(-1)
        lum = lum / max(1e-6, np.percentile(lum[a > 0.5], 98) if (a > 0.5).any() else 1)
        rgb = np.repeat(np.clip(lum, 0, 1)[..., None], 3, -1)
    img = np.dstack([rgb, a])
    img = np.pad(img, ((pad, pad), (pad, pad), (0, 0)))
    Image.fromarray((img * 255).round().astype(np.uint8), "RGBA").save(path)
    print("wrote", os.path.relpath(path, ROOT), img.shape[1], "x", img.shape[0])


def cut(name, names, folder, white=()):
    src = load(name)
    if src is None:
        return []
    rgb, a = key_magenta(src)
    boxes = components(a)
    out = []
    for i, (y0, x0, y1, x1, n) in enumerate(boxes[: len(names)]):
        path = os.path.join(folder, names[i] + ".png")
        save(rgb[y0:y1, x0:x1], a[y0:y1, x0:x1], path, white=names[i] in white)
        out.append(path)
    if len(boxes) != len(names):
        print("warning:", name, "has", len(boxes), "objects, expected", len(names))
    return out


def main():
    os.makedirs(OUT, exist_ok=True)
    made = []
    tile = load("raw1_kraft_tile.png")
    if tile is not None:
        p = os.path.join(UI, "Backgrounds", "kraft_tile.png")
        os.makedirs(os.path.dirname(p), exist_ok=True)
        Image.fromarray((tile * 255).astype(np.uint8)).resize((512, 512), Image.LANCZOS).save(p)
        print("wrote", os.path.relpath(p, ROOT))
        made.append(p)
    made += cut("raw2_paper_kit.png", ["paper_card", "paper_button", "paper_button_red", "paper_ribbon", "paper_tile"],
                os.path.join(UI, "Common"))
    made += cut("raw3_cranes.png", ["crane_up", "crane_down", "crane_red_up", "crane_red_down"], os.path.join(UI, "Mascot"))
    made += cut("raw4_board_kit.png", ["board_table", "board_hole", "board_cell"], BOARD, white=("board_cell",))
    if "--preview" in sys.argv or True:
        thumbs = [Image.open(p).convert("RGBA") for p in made]
        if thumbs:
            w = sum(min(300, t.width) for t in thumbs) + 10 * len(thumbs)
            sheet = Image.new("RGBA", (w, 320), (200, 166, 123, 255))
            x = 5
            for t in thumbs:
                t.thumbnail((300, 300))
                sheet.alpha_composite(t, (x, 10))
                x += t.width + 10
            sheet.save(os.path.join(OUT, "contact_batch1.png"))
            print("contact sheet", os.path.join(OUT, "contact_batch1.png"))


if __name__ == "__main__":
    main()
