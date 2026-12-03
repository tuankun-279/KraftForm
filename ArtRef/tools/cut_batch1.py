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
    # erode the edge 2 px: the anti-aliased rim is a magenta blend no despill fully fixes
    for _ in range(2):
        p = np.pad(a, 1, mode="edge")
        a = np.minimum.reduce([p[1:-1, 1:-1], p[:-2, 1:-1], p[2:, 1:-1], p[1:-1, :-2], p[1:-1, 2:]])
    # pixels still pinkish (red and blue well above green) lose their tint
    pink = np.clip((np.minimum(out[..., 0], out[..., 2]) - out[..., 1] - 0.06) * 4, 0, 1) * (a < 1)
    grey = out.mean(-1, keepdims=True)
    out = out * (1 - pink[..., None]) + grey * pink[..., None]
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
        lum = lum / max(1e-6, np.percentile(lum[a > 0.5], 80) if (a > 0.5).any() else 1)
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


def grain(rgb, path, size, inset=0):
    """Paper grain for the board shader: luminance with its median at 0.5 (grey 128 = no change), single channel."""
    if inset:
        rgb = rgb[inset:-inset, inset:-inset]
    lum = (rgb * [0.299, 0.587, 0.114]).sum(-1)
    g = np.clip(0.5 * lum / max(1e-6, np.median(lum)), 0, 1)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    Image.fromarray((g * 255).round().astype(np.uint8), "L").resize((size, size), Image.LANCZOS).save(path)
    print("wrote", os.path.relpath(path, ROOT), size, "x", size)
    return path


def cut_size(path):
    """Width of the cut/fold at the top-right corner: how far the first opaque row stops short of the right edge."""
    a = np.asarray(Image.open(path))[..., 3]
    rows = np.where((a > 127).any(1))[0]
    cols = np.where((a > 127).any(0))[0]
    top = rows[0] + 2
    right = np.where(a[top] > 127)[0][-1]
    return int(cols[-1] - right)


def main():
    os.makedirs(OUT, exist_ok=True)
    made = []
    tile = load("raw1_kraft_tile.png")
    if tile is not None:
        made.append(grain(tile, os.path.join(BOARD, "grain_kraft.png"), 512))
    # tinted by theme role in the game: white masks that keep the paper grain and the darker fold flap
    paper = ["paper_card", "paper_button", "paper_button_red", "paper_ribbon", "paper_tile"]
    made += cut("raw2_paper_kit.png", paper, os.path.join(UI, "Common"), white=("paper_card", "paper_button", "paper_ribbon", "paper_tile"))
    for n in ("paper_card", "paper_button", "paper_tile"):
        p = os.path.join(UI, "Common", n + ".png")
        if os.path.exists(p):
            print("cut corner", n, cut_size(p), "px")
    # the flap alone, same size as its piece: drawn on top in the fold (or accent-light) role, 9-sliced alike, so the
    # fold keeps the theme's warm colour instead of the grey of a white mask
    for n in ("paper_card", "paper_button", "paper_tile"):
        src = os.path.join(UI, "Common", n + ".png")
        if not os.path.exists(src):
            continue
        im = np.asarray(Image.open(src)).astype(np.float32) / 255.0
        h, w = im.shape[:2]
        c = cut_size(src) + 12
        yy, xx = np.mgrid[0:h, 0:w]
        flap = (im[..., 0] < 0.95) & (im[..., 3] > 0.5) & (xx >= w - c) & (yy <= c)
        out = np.zeros_like(im)
        out[..., :3] = 1.0
        out[..., 3] = np.where(flap, im[..., 3], 0)
        p = os.path.join(UI, "Common", n + "_flap.png")
        Image.fromarray((out * 255).round().astype(np.uint8), "RGBA").save(p)
        print("wrote", os.path.relpath(p, ROOT), "flap px", int(flap.sum()))
        made.append(p)
    red = os.path.join(UI, "Common", "paper_button_red.png")
    if os.path.exists(red):
        os.remove(red)   # the red button is the white one tinted by the accent role; its raw is only a colour check
        made.remove(red)
    made += cut("raw3_cranes.png", ["crane_up", "crane_down", "crane_red_up", "crane_red_down"], os.path.join(UI, "Mascot"))
    board = load("raw4_board_kit.png")
    if board is not None:
        rgb, a = key_magenta(board)
        y0, x0, y1, x1, _ = components(a)[0]
        made.append(grain(rgb[y0:y1, x0:x1], os.path.join(BOARD, "grain_board.png"), 256, inset=12))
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
